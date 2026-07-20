namespace RepoRar.Models;

public sealed record ArchiveProgressInfo(
    string Phase,
    string? CurrentItem,
    long ProcessedBytes,
    long? TotalBytes);
