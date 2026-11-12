using System.Diagnostics.Eventing.Reader;
using System.Xml.Linq;

namespace WfpLab;

public sealed record BlockEvent(
    DateTime Time, int EventId, uint ProcessId, string Application, string Direction,
    string Source, string Destination, int Protocol, ulong FilterId, ushort LayerId);

/// <summary>
/// Reads WFP block audits from the Security log: 5157 (connection blocked) and 5152 (packet dropped). Windows
/// writes them only when failure auditing is on for "Filtering Platform Connection" and "Filtering Platform
/// Packet Drop". Reading the Security log requires an elevated process.
/// </summary>
public static class AuditLog
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/win/2004/08/events/event";

    public static List<BlockEvent> ReadBlocks(TimeSpan window)
    {
        string xpath = "*[System[(EventID=5157 or EventID=5152) and " +
            $"TimeCreated[timediff(@SystemTime) <= {(long)window.TotalMilliseconds}]]]";
        EventLogQuery query = new EventLogQuery("Security", PathType.LogName, xpath) { ReverseDirection = true };
        List<BlockEvent> events = new List<BlockEvent>();
        using EventLogReader reader = new EventLogReader(query);
        for (EventRecord record = reader.ReadEvent(); record != null; record = reader.ReadEvent())
        {
            using (record)
                events.Add(Parse(record));
        }
        return events;
    }

    private static BlockEvent Parse(EventRecord record)
    {
        // The properties are positional; the XML names each field, which is easier to keep right.
        Dictionary<string, string> data = XDocument.Parse(record.ToXml()).Descendants(Ns + "Data")
            .ToDictionary(d => (string)d.Attribute("Name"), d => d.Value);
        string direction = data.GetValueOrDefault("Direction") switch
        {
            "%%14592" => "inbound",
            "%%14593" => "outbound",
            null => "",
            string other => other,
        };
        return new BlockEvent(
            record.TimeCreated ?? DateTime.MinValue,
            record.Id,
            uint.Parse(data.GetValueOrDefault("ProcessID") ?? data.GetValueOrDefault("ProcessId") ?? "0"),
            data.GetValueOrDefault("Application") ?? "",
            direction,
            $"{data.GetValueOrDefault("SourceAddress")}:{data.GetValueOrDefault("SourcePort")}",
            $"{data.GetValueOrDefault("DestAddress")}:{data.GetValueOrDefault("DestPort")}",
            int.Parse(data.GetValueOrDefault("Protocol") ?? "0"),
            ulong.Parse(data.GetValueOrDefault("FilterRTID") ?? "0"),
            ushort.Parse(data.GetValueOrDefault("LayerRTID") ?? "0"));
    }
}
