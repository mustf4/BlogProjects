using System.Diagnostics;

// Publisher, product, and minimum version together; the version resource is covered by the signature.
public sealed record PublisherRule(string Publisher, string? ProductName = null, Version? MinimumVersion = null)
{
    public bool Matches(SignatureCheck signature, FileVersionInfo file) =>
        signature.Status == SignatureStatus.Valid
        && string.Equals(signature.Publisher, Publisher, StringComparison.Ordinal)
        && (ProductName is null || string.Equals(file.ProductName, ProductName, StringComparison.OrdinalIgnoreCase))
        && (MinimumVersion is null || FileVersion(file) >= MinimumVersion);

    private static Version FileVersion(FileVersionInfo file) =>
        new(file.FileMajorPart, file.FileMinorPart, file.FileBuildPart, file.FilePrivatePart);
}
