using System.Security.Cryptography;

// The release key example from the article, wrapped in a method so that it compiles. The statements themselves are unchanged.
// ReleaseKeys is not from the article, which describes the embedded key in prose.
internal static class ReleaseKeys
{
    public const string CurrentPublicKey = "";
}

internal static class Examples
{
    public static ECDsa LoadReleaseKey()
    {
        // The public key ships inside the signed agent binary. The private key never touches build or update servers.
        ECDsa releaseKey = ECDsa.Create();
        releaseKey.ImportSubjectPublicKeyInfo(Convert.FromBase64String(ReleaseKeys.CurrentPublicKey), out _);
        return releaseKey;
    }
}
