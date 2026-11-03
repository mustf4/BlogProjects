using System.Security.Cryptography;
using System.Text.Json;

public sealed record UpdateFile(string Name, long Length, string Sha256);

public sealed record UpdateManifest(
    string Product,
    string Channel,
    Version Version,
    DateTimeOffset Expires,
    IReadOnlyList<UpdateFile> Files);

public sealed class UpdateRejectedException(string message) : Exception(message);

public interface IVersionStore
{
    // The highest version ever installed on this machine, stored where only SYSTEM can write.
    Version HighestInstalled { get; }
}

public sealed class ManifestVerifier(ECDsa releaseKey, IVersionStore versions, TimeProvider time)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public UpdateManifest Verify(byte[] manifestJson, byte[] signature, string product, string channel)
    {
        // Verify the exact bytes that were signed before parsing anything.
        if (!releaseKey.VerifyData(manifestJson, signature, HashAlgorithmName.SHA256))
            throw new UpdateRejectedException("The manifest signature is not valid.");

        UpdateManifest manifest = JsonSerializer.Deserialize<UpdateManifest>(manifestJson, JsonOptions)
            ?? throw new UpdateRejectedException("The manifest is empty.");

        if (manifest.Product != product || manifest.Channel != channel)
            throw new UpdateRejectedException("The manifest was issued for a different product or channel.");

        if (manifest.Expires <= time.GetUtcNow())
            throw new UpdateRejectedException("The manifest has expired.");

        if (manifest.Version <= versions.HighestInstalled)
            throw new UpdateRejectedException($"Version {manifest.Version} is not newer than {versions.HighestInstalled}.");

        return manifest;
    }
}
