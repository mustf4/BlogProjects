public sealed class ReconnectionRecovery(
    IDeviceIdentity identity,
    IRevocationSync revocations,
    IPolicySync policy,
    IVerdictCache verdicts,
    IRescanQueue rescans,
    ITelemetryUploader telemetry,
    IUpdateChecker updates)
{
    public async Task RecoverAsync(CancellationToken ct)
    {
        await identity.ReauthenticateAsync(ct);                       // the device proves who it is first
        await revocations.ApplyAsync(ct);                             // revoked grants, certificates, and exceptions
        await policy.RefreshAsync(ct);                                // then the current signed policy
        await verdicts.InvalidateOlderThanAsync(policy.CurrentVersion, ct);
        await rescans.QueueAllowedWhileOfflineAsync(ct);              // decisions made with less information get a second look
        await telemetry.UploadQueuedAsync(ct);                        // including the gaps the device knows about
        await updates.CheckAsync(ct);                                 // and then catch up on agent updates
    }
}
