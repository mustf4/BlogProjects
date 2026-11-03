using System.Security.Cryptography.X509Certificates;

public static class OfflineCertificateValidation
{
    public static bool Validate(X509Certificate2 certificate, X509Certificate2 organizationRoot, DateTimeOffset trustedNow)
    {
        using X509Chain chain = new X509Chain();
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;    // only our own PKI
        chain.ChainPolicy.CustomTrustStore.Add(organizationRoot);
        chain.ChainPolicy.RevocationMode = X509RevocationMode.Offline;       // cached revocation data only
        chain.ChainPolicy.VerificationTime = trustedNow.UtcDateTime;         // the trusted clock, not the raw local clock

        if (chain.Build(certificate))
            return true;

        // Offline, "revocation status unknown" is expected. Accept it only when nothing else is wrong.
        const X509ChainStatusFlags offlineOnly = X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.OfflineRevocation;
        return chain.ChainStatus.All(status => (status.Status & ~offlineOnly) == 0);
    }
}
