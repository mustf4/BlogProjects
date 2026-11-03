using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;

public sealed record DnsRecord(string Name, ushort Type, uint Ttl, string Data);

public sealed record DnsAnswer(int ResponseCode, bool Authoritative, bool AuthenticData, IReadOnlyList<DnsRecord> Records);

// A minimal DNS client over UDP: one question, A/AAAA/CNAME answers. Enough to see what a specific
// server answers, with TTLs and flags, without going through the Windows DNS Client cache or the hosts file.
public static class DnsWire
{
    public const ushort A = 1, CNAME = 5, AAAA = 28;

    public static async Task<DnsAnswer> QueryAsync(IPAddress server, string name, ushort type, CancellationToken ct)
    {
        ushort id = (ushort)Random.Shared.Next(ushort.MaxValue);
        byte[] query = BuildQuery(id, name, type);

        using UdpClient udp = new UdpClient(server.AddressFamily);
        await udp.SendAsync(query, new IPEndPoint(server, 53), ct);
        while (true)
        {
            UdpReceiveResult result = await udp.ReceiveAsync(ct);
            // Accept only the answer to our question, from the server we asked.
            if (result.RemoteEndPoint.Address.Equals(server) && result.Buffer.Length >= 12
                && BinaryPrimitives.ReadUInt16BigEndian(result.Buffer) == id)
                return Parse(result.Buffer);
        }
    }

    private static byte[] BuildQuery(ushort id, string name, ushort type)
    {
        List<byte> packet = new List<byte>(64);
        // Flags: recursion desired, and the AD bit, which asks a validating resolver to report DNSSEC validation.
        packet.AddRange([(byte)(id >> 8), (byte)id, 0x01, 0x20, 0, 1, 0, 0, 0, 0, 0, 0]);
        foreach (string label in name.TrimEnd('.').Split('.'))
        {
            packet.Add((byte)label.Length);
            packet.AddRange(Encoding.ASCII.GetBytes(label));
        }
        packet.AddRange([0, (byte)(type >> 8), (byte)type, 0, 1]);                          // end of name, type, class IN
        return packet.ToArray();
    }

    private static DnsAnswer Parse(byte[] m)
    {
        ushort flags = BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(2));
        int questions = BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(4));
        int answers = BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(6));
        int offset = 12;
        for (int i = 0; i < questions; i++)
        {
            ReadName(m, ref offset);
            offset += 4;                                                                     // type and class
        }

        List<DnsRecord> records = new List<DnsRecord>();
        for (int i = 0; i < answers; i++)
        {
            string owner = ReadName(m, ref offset);
            ushort type = BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(offset));
            uint ttl = BinaryPrimitives.ReadUInt32BigEndian(m.AsSpan(offset + 4));
            int length = BinaryPrimitives.ReadUInt16BigEndian(m.AsSpan(offset + 8));
            int dataOffset = offset + 10;
            string data = type switch
            {
                A or AAAA => new IPAddress(m.AsSpan(dataOffset, length)).ToString(),
                CNAME => ReadName(m, ref dataOffset),
                _ => $"({length} bytes of type {type})",
            };
            records.Add(new DnsRecord(owner, type, ttl, data));
            offset += 10 + length;
        }
        return new DnsAnswer(flags & 0x000F, (flags & 0x0400) != 0, (flags & 0x0020) != 0, records);
    }

    // Names can be compressed: a pointer (two top bits set) refers to a name earlier in the message.
    private static string ReadName(byte[] m, ref int offset)
    {
        List<string> labels = new List<string>();
        int position = offset;
        bool jumped = false;
        for (int hops = 0; hops < 64; hops++)
        {
            byte length = m[position];
            if (length == 0)
            {
                if (!jumped) offset = position + 1;
                return string.Join('.', labels);
            }
            if ((length & 0xC0) == 0xC0)
            {
                if (!jumped) offset = position + 2;
                position = ((length & 0x3F) << 8) | m[position + 1];
                jumped = true;
                continue;
            }
            labels.Add(Encoding.ASCII.GetString(m, position + 1, length));
            position += length + 1;
        }
        throw new InvalidDataException("Name compression loop in DNS response.");
    }
}
