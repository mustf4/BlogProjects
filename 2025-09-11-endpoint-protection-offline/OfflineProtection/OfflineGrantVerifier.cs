using System.Security.Cryptography;
using System.Text;

public sealed record OfflineGrant(string DeviceId, string Action, DateTimeOffset NotAfter, string GrantId);

public interface IRevocationList
{
    bool Contains(string grantId);
}

public sealed class OfflineGrantVerifier(ECDsa grantKey, TrustedClock clock, string deviceId, IRevocationList revoked)
{
    public bool IsValid(OfflineGrant grant, byte[] signature, string action)
    {
        // A real format should use a canonical encoding rather than a separator.
        byte[] payload = Encoding.UTF8.GetBytes($"{grant.DeviceId}|{grant.Action}|{grant.NotAfter:O}|{grant.GrantId}");

        return grantKey.VerifyData(payload, signature, HashAlgorithmName.SHA256)
            && grant.DeviceId == deviceId          // bound to this device
            && grant.Action == action             // and to one action
            && clock.Now < grant.NotAfter         // for a short time
            && !revoked.Contains(grant.GrantId);  // unless the device has already heard otherwise
    }
}
