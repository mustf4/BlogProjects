using System.Security.Cryptography;

public static class UpdateStaging
{
    public static async Task<string> StageAsync(Stream download, UpdateFile expected, string stagingFolder, CancellationToken ct)
    {
        // Only the file name comes from the manifest. The folder is ours and writable only by SYSTEM and Administrators.
        string path = Path.Combine(stagingFolder, Path.GetFileName(expected.Name));
        using IncrementalHash sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long total = 0;

        await using (FileStream file = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            byte[] buffer = new byte[81_920];
            int read;
            while ((read = await download.ReadAsync(buffer, ct)) > 0)
            {
                total += read;
                if (total > expected.Length)
                    break;   // never write more than the manifest allows
                sha.AppendData(buffer, 0, read);
                await file.WriteAsync(buffer.AsMemory(0, read), ct);
            }
        }

        string hash = Convert.ToHexString(sha.GetHashAndReset());
        if (total != expected.Length || !hash.Equals(expected.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(path);
            throw new UpdateRejectedException($"{expected.Name} does not match the signed manifest.");
        }
        return path;
    }
}
