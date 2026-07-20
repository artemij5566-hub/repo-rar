namespace RepoRar.Models;

public sealed class ArchiveEntryRow
{
    public required string Key { get; init; }
    public required string Name { get; init; }
    public long Size { get; init; }
    public required string Type { get; init; }
    public DateTime? Modified { get; init; }
    public bool IsDirectory { get; init; }
}
