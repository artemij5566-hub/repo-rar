using System.IO;
using RepoRar.Models;

namespace RepoRar.Services;

public static class FileGlyphResolver
{
    public static FileListGlyphKind ForFileSystem(bool isParentPlaceholder, bool isDirectory, string fileName, bool isSupportedArchive)
    {
        if (isParentPlaceholder)
        {
            return FileListGlyphKind.ParentUp;
        }

        if (isDirectory)
        {
            return FileListGlyphKind.YellowFolder;
        }

        if (isSupportedArchive)
        {
            return FileListGlyphKind.EmeraldArchiveBooks;
        }

        return FromExtension(fileName);
    }

    public static FileListGlyphKind ForArchiveEntry(bool isParentPlaceholder, bool isArchiveVirtualDirectory, string entryName, bool isSupportedArchive)
    {
        if (isParentPlaceholder)
        {
            return FileListGlyphKind.ParentUp;
        }

        if (isArchiveVirtualDirectory)
        {
            return FileListGlyphKind.YellowFolder;
        }

        if (isSupportedArchive)
        {
            return FileListGlyphKind.EmeraldArchiveBooks;
        }

        return FromExtension(entryName);
    }

    private static FileListGlyphKind FromExtension(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".txt" or ".log" or ".md" or ".rtf" or ".csv" or ".ini" or ".cfg" or ".gitignore" => FileListGlyphKind.TextDocument,
            ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp" or ".tif" or ".tiff" or ".ico" or ".heic" or ".svg" => FileListGlyphKind.ImageFile,
            ".mp4" or ".mkv" or ".avi" or ".mov" or ".wmv" or ".webm" or ".m4v" => FileListGlyphKind.VideoFile,
            ".mp3" or ".wav" or ".flac" or ".aac" or ".ogg" or ".wma" or ".m4a" => FileListGlyphKind.AudioFile,
            ".exe" or ".msi" or ".bat" or ".cmd" or ".ps1" or ".scr" or ".com" => FileListGlyphKind.Executable,
            ".pdf" => FileListGlyphKind.Pdf,
            ".xls" or ".xlsx" or ".ods" => FileListGlyphKind.OfficeSpreadsheet,
            ".doc" or ".docx" or ".odt" => FileListGlyphKind.OfficeDocument,
            ".ppt" or ".pptx" or ".odp" => FileListGlyphKind.OfficePresentation,
            ".db" or ".sqlite" or ".mdb" or ".accdb" => FileListGlyphKind.Database,
            ".html" or ".htm" or ".xhtml" or ".xml" or ".xsl" or ".xslt" or ".xaml" => FileListGlyphKind.XmlOrWeb,
            ".json" or ".yaml" or ".yml" or ".toml" => FileListGlyphKind.JsonOrData,
            ".cs" or ".csx" or ".vb" or ".fs" or ".fsx" or ".js" or ".ts" or ".tsx" or ".jsx" or ".java" or ".kt" or ".go" or ".rs" or ".cpp" or ".c" or ".h" or ".hpp" or ".py" or ".rb" or ".php" or ".swift" or ".sql" or ".psm1" => FileListGlyphKind.CodeSource,
            _ => FileListGlyphKind.GenericFile,
        };
    }
}
