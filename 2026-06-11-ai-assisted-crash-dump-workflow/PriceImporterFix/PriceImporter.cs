using System.Globalization;
using Microsoft.Extensions.Logging;

public sealed class PriceImporter(ILogger<PriceImporter> logger)
{
    private readonly Dictionary<string, decimal> _prices = new();
    public int Count => _prices.Count;

    // An exception that escapes async void terminates the process, so the handler only delegates and logs.
    public async void OnBatchReceived(object? sender, string[] lines)
    {
        try
        {
            int rejected = await ImportAsync(lines);
            if (rejected > 0)
                logger.LogWarning("Rejected {Rejected} of {Total} price lines", rejected, lines.Length);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Price batch failed");
        }
    }

    public async Task<int> ImportAsync(string[] lines)
    {
        await Task.Yield();
        int rejected = 0;
        foreach (string line in lines)
        {
            // AllowDecimalPoint only: the default styles accept "7,25" as 725 because of the thousands separator.
            string[] parts = line.Split(';');
            if (parts.Length == 2 && decimal.TryParse(parts[1], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal price))
                _prices[parts[0]] = price;
            else
                rejected++;
        }
        return rejected;
    }
}
