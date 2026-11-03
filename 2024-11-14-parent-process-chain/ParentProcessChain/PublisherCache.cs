using System.Collections.Concurrent;

public interface ISignatureVerifier
{
    // Wraps WinVerifyTrust. Returns the verified publisher name, or null when the file is not validly signed.
    string? GetPublisher(string path);
}

public sealed class PublisherCache(ISignatureVerifier verifier)
{
    // The key changes when the file changes, so a modified file is verified again.
    private readonly record struct FileStamp(string Path, DateTime LastWriteUtc, long Length);

    // Bound this in a real product, for example with a size-limited MemoryCache.
    private readonly ConcurrentDictionary<FileStamp, Lazy<Task<string?>>> _cache = new();

    // Returns the verified publisher, or null when the file is unsigned or verification did not finish in time.
    public string? TryGet(string path, TimeSpan budget)
    {
        FileStamp stamp;
        try
        {
            FileInfo file = new FileInfo(path);
            stamp = new(path.ToUpperInvariant(), file.LastWriteTimeUtc, file.Length);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }

        Task<string?> task = _cache.GetOrAdd(stamp, s => new Lazy<Task<string?>>(() => Task.Run(() => Verify(s.Path)))).Value;
        return task.Wait(budget) ? task.Result : null;
    }

    private string? Verify(string path)
    {
        try { return verifier.GetPublisher(path); }
        catch (Exception) { return null; }   // treated as unsigned
    }
}
