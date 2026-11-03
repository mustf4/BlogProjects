using System.Security.Cryptography;

public static class LocalIntegrityKey
{
    // Protected with DPAPI under the service account. For a LocalSystem service, only SYSTEM can unprotect it.
    public static byte[] LoadOrCreate(string path)
    {
        if (File.Exists(path))
            return ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);

        byte[] key = RandomNumberGenerator.GetBytes(32);
        File.WriteAllBytes(path, ProtectedData.Protect(key, null, DataProtectionScope.CurrentUser));
        return key;
    }
}
