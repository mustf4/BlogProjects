using System.Net;
using WfpLab;

// WfpLab: answers "who decided the fate of this connection?" from the Windows Filtering Platform itself.
// All commands need an elevated prompt: the engine's policy and the Security log are administrator-only.
if (args.Length == 0)
{
    PrintUsage();
    return 1;
}

try
{
    switch (args[0])
    {
        case "summary":
            Commands.Summary(args.Length > 1 ? args[1] : "connect-v4");
            break;
        case "filter" when args.Length > 1:
            Commands.ExplainFilter(ulong.Parse(args[1]));
            break;
        case "blocked":
            Commands.Blocked(TimeSpan.FromMinutes(args.Length > 1 ? double.Parse(args[1]) : 10));
            break;
        case "arbitration":
            await Arbitration.RunAsync(IPEndPoint.Parse(args.Length > 1 ? args[1] : "1.1.1.1:443"));
            break;
        default:
            PrintUsage();
            return 1;
    }
    return 0;
}
catch (WfpException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}
catch (UnauthorizedAccessException)
{
    Console.Error.WriteLine("Access denied: run WfpLab from an elevated prompt.");
    return 2;
}

static void PrintUsage()
{
    Console.WriteLine("""
        WfpLab summary [connect-v4|recv-accept-v4]   sublayers and filters in a layer, in evaluation order
        WfpLab filter <id>                           explain one filter by run-time ID
        WfpLab blocked [minutes]                     recent 5157/5152 audits, resolved to filters and owners
        WfpLab arbitration [ipv4:port]               measure filter arbitration (temporary filters, this process only)
        """);
}
