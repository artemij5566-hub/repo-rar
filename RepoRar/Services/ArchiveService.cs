using System.IO;
using System.Linq;
using RepoRar.Models;
using SharpCompress.Archives;
using SharpCompress.Archives.Zip;
using SharpCompress.Common;
using SharpCompress.Readers;
using SharpCompress.Writers;
using SharpCompress.Writers.Zip;

namespace RepoRar.Services;

public sealed class ArchiveService : IArchiveService
{
    public static readonly string[] SupportedArchiveExtensions =
    [
        ".zip", ".rar", ".7z", ".7zip", ".tar", ".gz", ".tgz", ".gzip",
    ];

    private static readonly HashSet<string> ArchiveExtensions = new(SupportedArchiveExtensions, StringComparer.OrdinalIgnoreCase);

    private const int CopyBufferSize = 1024 * 1024;

    public static bool IsSupportedArchiveExtension(string pathOrName)
    {
        if (string.IsNullOrEmpty(pathOrName))
        {
            return false;
        }

        if (pathOrName.EndsWith(".tar.gz", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var ext = Path.GetExtension(pathOrName);
        return ArchiveExtensions.Contains(ext);
    }

    public bool IsArchivePath(string path) => IsSupportedArchiveExtension(path);

    /// <summary>
    /// Единая точка открытия архивов (RAR/ZIP/7z/…): поток с FileShare и последовательным чтением — стабильнее при блокировках и для RAR в сети.
    /// </summary>
    private static IArchive OpenArchiveForRead(string archivePath)
    {
        var fs = new FileStream(
            archivePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            CopyBufferSize,
            FileOptions.SequentialScan);

        return ArchiveFactory.Open(
            fs,
            new ReaderOptions
            {
                LeaveStreamOpen = false,
            });
    }

    public async Task<IReadOnlyList<ArchiveEntryRow>> ListArchiveEntriesAsync(
        string archivePath,
        CancellationToken cancellationToken = default)
    {
        return await Task.Run(
                () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    using var archive = OpenArchiveForRead(archivePath);
                    var list = new List<ArchiveEntryRow>(archive.Entries.Count());
                    foreach (var e in archive.Entries)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        var key = e.Key ?? string.Empty;
                        var name = Path.GetFileName(key.TrimEnd('/', '\\'));
                        if (string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(key))
                        {
                            name = key.TrimEnd('/', '\\');
                        }

                        list.Add(
                            new ArchiveEntryRow
                            {
                                Key = key,
                                Name = string.IsNullOrEmpty(name) ? key : name,
                                Size = e.Size,
                                Type = e.IsDirectory ? "Папка" : "Файл",
                                Modified = e.LastModifiedTime,
                                IsDirectory = e.IsDirectory,
                            });
                    }

                    return (IReadOnlyList<ArchiveEntryRow>)list;
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task ExtractArchiveAsync(
        string archivePath,
        string destinationDirectory,
        IReadOnlyList<string>? entryKeys,
        IProgress<ArchiveProgressInfo>? progress,
        CancellationToken cancellationToken = default)
    {
        await Task.Run(
                async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Directory.CreateDirectory(destinationDirectory);

                    using var archive = OpenArchiveForRead(archivePath);
                    var entries = archive.Entries.Where(e => !e.IsDirectory).ToList();
                    if (entryKeys is { Count: > 0 })
                    {
                        var set = new HashSet<string>(entryKeys.Where(s => !string.IsNullOrEmpty(s)), StringComparer.OrdinalIgnoreCase);
                        entries = entries.Where(e => e.Key is not null && set.Contains(e.Key)).ToList();
                    }

                    long total = entries.Sum(e => (long)e.Size);
                    long done = 0;
                    progress?.Report(new ArchiveProgressInfo("Распаковка", null, 0, total));

                    foreach (var entry in entries)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        progress?.Report(
                            new ArchiveProgressInfo("Распаковка", entry.Key, done, total));

                        var destPath = Path.GetFullPath(
                            Path.Combine(
                                destinationDirectory,
                                (entry.Key ?? string.Empty).Replace('/', Path.DirectorySeparatorChar)));

                        if (!destPath.StartsWith(Path.GetFullPath(destinationDirectory), StringComparison.Ordinal))
                        {
                            throw new InvalidOperationException(
                                $"Path traversal detected: '{entry.Key}' resolves outside the target directory.");
                        }

                        var dir = Path.GetDirectoryName(destPath);
                        if (!string.IsNullOrEmpty(dir))
                        {
                            Directory.CreateDirectory(dir);
                        }

                        await using (var input = entry.OpenEntryStream())
                        await using (var output = new FileStream(
                                         destPath,
                                         FileMode.Create,
                                         FileAccess.Write,
                                         FileShare.None,
                                         CopyBufferSize,
                                         FileOptions.Asynchronous | FileOptions.SequentialScan))
                        {
                            await input
                                .CopyToAsync(output, CopyBufferSize, cancellationToken)
                                .ConfigureAwait(false);
                        }

                        done += entry.Size;
                    }

                    progress?.Report(new ArchiveProgressInfo("Готово", null, done, total));
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task CreateArchiveAsync(
        IReadOnlyList<string> sourcePaths,
        string archiveFilePath,
        ArchiveWriteFormat format,
        IProgress<ArchiveProgressInfo>? progress,
        CancellationToken cancellationToken = default)
    {
        if (sourcePaths.Count == 0)
        {
            throw new ArgumentException("Нет файлов для архивации.", nameof(sourcePaths));
        }

        var files = CollectFiles(sourcePaths);
        if (files.Count == 0)
        {
            throw new InvalidOperationException("Не найдено ни одного файла для добавления.");
        }

        long totalBytes = files.Sum(f => f.Length);
        long processed = 0;

        await Task.Run(
                async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (File.Exists(archiveFilePath))
                    {
                        File.Delete(archiveFilePath);
                    }

                    if (format == ArchiveWriteFormat.Zip)
                    {
                        await using var outStream = new FileStream(
                            archiveFilePath,
                            FileMode.CreateNew,
                            FileAccess.ReadWrite,
                            FileShare.None,
                            CopyBufferSize,
                            FileOptions.Asynchronous | FileOptions.RandomAccess);

                        using var zip = ZipArchive.Create();
                        foreach (var file in files)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            progress?.Report(
                                new ArchiveProgressInfo("Архивация (ZIP)", file.RelativeKey, processed, totalBytes));

                            var fs = new FileStream(
                                file.FullPath,
                                FileMode.Open,
                                FileAccess.Read,
                                FileShare.ReadWrite | FileShare.Delete,
                                CopyBufferSize,
                                FileOptions.Asynchronous | FileOptions.SequentialScan);

                            zip.AddEntry(
                                file.RelativeKey,
                                fs,
                                closeStream: true,
                                fs.Length,
                                File.GetLastWriteTimeUtc(file.FullPath));

                            processed += file.Length;
                        }

                        zip.SaveTo(outStream, new ZipWriterOptions(CompressionType.Deflate));
                    }
                    else
                    {
                        await using var outStream = new FileStream(
                            archiveFilePath,
                            FileMode.CreateNew,
                            FileAccess.Write,
                            FileShare.None,
                            CopyBufferSize,
                            FileOptions.Asynchronous | FileOptions.SequentialScan);

                        using var writer = WriterFactory.Open(
                            outStream,
                            ArchiveType.SevenZip,
                            new WriterOptions(CompressionType.LZMA));

                        foreach (var file in files)
                        {
                            cancellationToken.ThrowIfCancellationRequested();
                            progress?.Report(
                                new ArchiveProgressInfo("Архивация (7Z)", file.RelativeKey, processed, totalBytes));

                            await using var fs = new FileStream(
                                file.FullPath,
                                FileMode.Open,
                                FileAccess.Read,
                                FileShare.ReadWrite | FileShare.Delete,
                                CopyBufferSize,
                                FileOptions.Asynchronous | FileOptions.SequentialScan);

                            writer.Write(
                                file.RelativeKey,
                                fs,
                                File.GetLastWriteTimeUtc(file.FullPath));

                            processed += file.Length;
                        }
                    }

                    progress?.Report(new ArchiveProgressInfo("Готово", null, processed, totalBytes));
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task TestArchiveAsync(
        string archivePath,
        IProgress<ArchiveProgressInfo>? progress,
        CancellationToken cancellationToken = default)
    {
        await Task.Run(
                async () =>
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    using var archive = OpenArchiveForRead(archivePath);
                    var entries = archive.Entries.Where(e => !e.IsDirectory).ToList();
                    long total = entries.Sum(e => (long)e.Size);
                    long done = 0;

                    foreach (var entry in entries)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        progress?.Report(new ArchiveProgressInfo("Проверка", entry.Key, done, total));

                        await using var s = entry.OpenEntryStream();
                        await s.CopyToAsync(Stream.Null, cancellationToken).ConfigureAwait(false);
                        done += entry.Size;
                    }

                    progress?.Report(new ArchiveProgressInfo("Проверка завершена", null, done, total));
                },
                cancellationToken)
            .ConfigureAwait(false);
    }

    private static List<FileAddRequest> CollectFiles(IReadOnlyList<string> sourcePaths)
    {
        var list = new List<FileAddRequest>();
        foreach (var root in sourcePaths)
        {
            var full = Path.GetFullPath(root);
            if (File.Exists(full))
            {
                list.Add(new FileAddRequest(full, Path.GetFileName(full), new FileInfo(full).Length));
            }
            else if (Directory.Exists(full))
            {
                var rootName = new DirectoryInfo(full).Name;
                foreach (var file in Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories))
                {
                    var rel = Path.Combine(rootName, Path.GetRelativePath(full, file));
                    rel = rel.Replace('\\', '/');
                    list.Add(new FileAddRequest(file, rel, new FileInfo(file).Length));
                }
            }
        }

        return list;
    }

    private sealed record FileAddRequest(string FullPath, string RelativeKey, long Length);
}
