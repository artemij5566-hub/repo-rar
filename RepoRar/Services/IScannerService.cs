namespace RepoRar.Services;

public enum ScanMode
{
    WindowsDefender,
    Sha256HashOnly,
}

public sealed record ScanResult(bool Success, string Summary, int? ExitCode);

public interface IScannerService
{
    Task<ScanResult> ScanPathAsync(
        string path,
        ScanMode mode,
        CancellationToken cancellationToken = default);
}
