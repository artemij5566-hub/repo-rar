namespace RepoRar.Services;

/// <summary>Проверка репутации файла по SHA-256 (VirusTotal и др.).</summary>
public interface IReputationScanService
{
    Task<ReputationLookupResult> LookupFileAsync(string filePath, CancellationToken cancellationToken = default);
}

public sealed record ReputationLookupResult(bool Success, string Summary, string? Sha256Hex);
