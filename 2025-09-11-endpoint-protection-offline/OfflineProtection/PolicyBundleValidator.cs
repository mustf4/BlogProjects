using System.Security.Cryptography;
using System.Text.Json;

public enum PolicyState { Current, Stale, Expired }

public sealed record PolicyBundle(
    string DeviceGroup,
    long Version,
    DateTimeOffset IssuedAt,
    DateTimeOffset RefreshAfter,
    DateTimeOffset NotAfter,
    JsonElement Rules);

public interface IPolicyVersionStore
{
    long HighestPolicyVersion { get; }
}

public sealed class PolicyBundleValidator(ECDsa policyKey, TrustedClock clock, IPolicyVersionStore versions)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public (PolicyBundle Bundle, PolicyState State) Validate(byte[] bundleJson, byte[] signature, string deviceGroup)
    {
        if (!policyKey.VerifyData(bundleJson, signature, HashAlgorithmName.SHA256))
            throw new InvalidDataException("The policy signature is not valid.");

        PolicyBundle bundle = JsonSerializer.Deserialize<PolicyBundle>(bundleJson, JsonOptions)
            ?? throw new InvalidDataException("The policy is empty.");

        if (bundle.DeviceGroup != deviceGroup)
            throw new InvalidDataException("The policy was issued for a different device group.");

        // Like updates, policies only move forward.
        if (bundle.Version < versions.HighestPolicyVersion)
            throw new InvalidDataException($"Policy version {bundle.Version} is older than {versions.HighestPolicyVersion}.");

        // A signed issue time is a trustworthy lower bound for the current time.
        clock.Observe(bundle.IssuedAt);

        DateTimeOffset now = clock.Now;
        PolicyState state = now >= bundle.NotAfter ? PolicyState.Expired
            : now >= bundle.RefreshAfter ? PolicyState.Stale
            : PolicyState.Current;
        return (bundle, state);
    }
}
