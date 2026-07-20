using RepoRar.Models;

namespace RepoRar.Services;

public interface IArchiveService
{
    bool IsArchivePath(string path);

    Task<IReadOnlyList<ArchiveEntryRow>> ListArchiveEntriesAsync(
        string archivePath,
        CancellationToken cancellationToken = default);

    Task ExtractArchiveAsync(
        string archivePath,
        string destinationDirectory,
        IReadOnlyList<string>? entryKeys,
        IProgress<ArchiveProgressInfo>? progress,
        CancellationToken cancellationToken = default);

    Task CreateArchiveAsync(
        IReadOnlyList<string> sourcePaths,
        string archiveFilePath,
        ArchiveWriteFormat format,
        IProgress<ArchiveProgressInfo>? progress,
        CancellationToken cancellationToken = default);

    Task TestArchiveAsync(
        string archivePath,
        IProgress<ArchiveProgressInfo>? progress,
        CancellationToken cancellationToken = default);
}
