// Not from the article: minimal definitions of what the article's code assumes, so that the project compiles.

public interface IDeviceIdentity { Task ReauthenticateAsync(CancellationToken ct); }

public interface IRevocationSync { Task ApplyAsync(CancellationToken ct); }

public interface IPolicySync { long CurrentVersion { get; } Task RefreshAsync(CancellationToken ct); }

public interface IVerdictCache { Task InvalidateOlderThanAsync(long policyVersion, CancellationToken ct); }

public interface IRescanQueue { Task QueueAllowedWhileOfflineAsync(CancellationToken ct); }

public interface ITelemetryUploader { Task UploadQueuedAsync(CancellationToken ct); }

public interface IUpdateChecker { Task CheckAsync(CancellationToken ct); }
