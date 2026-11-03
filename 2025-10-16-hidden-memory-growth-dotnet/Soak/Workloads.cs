using System.Buffers;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;

public readonly record struct Request(int Tenant, int Report, int PayloadSize, int Seed)
{
    public string Key => $"tenant-{Tenant}/report-{Report}";

    // Stands in for reading a request body or a file: deterministic content of the requested size.
    public void Fill(Span<byte> destination) => new Random(Seed).NextBytes(destination);
}

public interface IReportService
{
    int Handle(Request request);
}

// Typical first version: correct, and no leak, but every request allocates large temporary
// objects, and the cache is bounded only by the number of distinct keys.
public sealed class NaiveReportService : IReportService
{
    private readonly ConcurrentDictionary<string, string> _recent = new();

    public int Handle(Request request)
    {
        byte[] payload = new byte[request.PayloadSize];      // 100-400 KB: a new large object every time
        request.Fill(payload);

        StringBuilder json = new StringBuilder();
        json.Append("{\"samples\":[");
        for (int i = 0; i < payload.Length; i += 16)
            json.Append(payload[i]).Append(',');
        json.Length--;                                     // remove the trailing comma
        json.Append("]}");

        string report = json.ToString();                      // another large object
        _recent[request.Key] = report;                     // kept as UTF-16, twice the size of the UTF-8 we send
        return report.Length;
    }
}

// Same output, same cache keys. The scratch memory is reused, and the cache is bounded by bytes.
public sealed class PooledReportService(MemoryCache recent) : IReportService
{
    [ThreadStatic] private static ArrayBufferWriter<byte>? t_output;

    public int Handle(Request request)
    {
        byte[] payload = ArrayPool<byte>.Shared.Rent(request.PayloadSize);
        try
        {
            Span<byte> span = payload.AsSpan(0, request.PayloadSize);   // a rented array can be larger than requested
            request.Fill(span);

            ArrayBufferWriter<byte> output = t_output ??= new ArrayBufferWriter<byte>(512 * 1024);
            output.ResetWrittenCount();                          // reuse this thread's buffer
            using (Utf8JsonWriter writer = new Utf8JsonWriter(output))
            {
                writer.WriteStartObject();
                writer.WriteStartArray("samples");
                for (int i = 0; i < span.Length; i += 16)
                    writer.WriteNumberValue(span[i]);
                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            byte[] report = output.WrittenSpan.ToArray();           // allocate only what we keep
            recent.Set(request.Key, report, new MemoryCacheEntryOptions { Size = report.Length });
            return report.Length;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(payload);
        }
    }
}
