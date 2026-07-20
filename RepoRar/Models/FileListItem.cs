namespace RepoRar.Models;

public sealed class FileListItem
{
    public required string Name { get; init; }
    public required string FullPath { get; init; }
    public long Size { get; init; }
    public required string Type { get; init; }
    public DateTime Modified { get; init; }
    public bool IsDirectory { get; init; }
    public bool IsParentPlaceholder { get; init; }

    /// <summary>Папка внутри открытого архива (навигация без распаковки).</summary>
    public bool IsArchiveVirtualDirectory { get; init; }

    /// <summary>Расширение поддерживается Repo rar (иконка как у WinRAR).</summary>
    public bool IsSupportedArchive { get; init; }

    /// <summary>Иконка строки (папка Shell, изумрудные «книги», тип файла).</summary>
    public FileListGlyphKind GlyphKind { get; init; }
}
