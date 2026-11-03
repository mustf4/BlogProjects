using System.Globalization;

// A small worker with a realistic bug: an exception escapes an async void event handler.
// Nothing can catch it, so the runtime terminates the process.
PriceImporter importer = new PriceImporter();
PriceFeed feed = new PriceFeed();
feed.BatchReceived += importer.OnBatchReceived;

Log.Write($"worker {Environment.ProcessId} started");
feed.Publish(["SKU-1001;19.99", "SKU-1002;4.50"]);
await Task.Delay(500);
feed.Publish(["sku;price", "SKU-1003;12.00"]);   // this supplier's file starts with a header line
await Task.Delay(2000);
Log.Write("worker finished");

public static class Log
{
    public static readonly string Path = System.IO.Path.Combine(AppContext.BaseDirectory, "worker.log");
    public static void Write(string message)
    {
        string line = $"{DateTime.UtcNow:O} {message}";
        Console.WriteLine(line);
        File.AppendAllText(Path, line + Environment.NewLine);
    }
}

public sealed class PriceFeed
{
    public event EventHandler<string[]>? BatchReceived;
    public void Publish(string[] lines) => BatchReceived?.Invoke(this, lines);
}

public sealed class PriceImporter
{
    private readonly Dictionary<string, decimal> _prices = new();

    public async void OnBatchReceived(object? sender, string[] lines)
    {
        await Task.Yield();   // continues on the thread pool, away from the caller's try/catch
        foreach (string line in lines)
        {
            string[] parts = line.Split(';');
            _prices[parts[0]] = decimal.Parse(parts[1], CultureInfo.InvariantCulture);
        }
        Log.Write($"imported {lines.Length} prices, {_prices.Count} total");
    }
}
