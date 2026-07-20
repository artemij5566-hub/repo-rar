using System.Windows;
using System.Windows.Controls;
using RepoRar.Models;

namespace RepoRar.Selectors;

public sealed class FileListGlyphTemplateSelector : DataTemplateSelector
{
    public DataTemplate? ParentUpTemplate { get; set; }

    public DataTemplate? YellowFolderTemplate { get; set; }

    public DataTemplate? EmeraldArchiveBooksTemplate { get; set; }

    public DataTemplate? TextDocumentTemplate { get; set; }

    public DataTemplate? ImageFileTemplate { get; set; }

    public DataTemplate? VideoFileTemplate { get; set; }

    public DataTemplate? AudioFileTemplate { get; set; }

    public DataTemplate? CodeSourceTemplate { get; set; }

    public DataTemplate? ExecutableTemplate { get; set; }

    public DataTemplate? PdfTemplate { get; set; }

    public DataTemplate? OfficeSpreadsheetTemplate { get; set; }

    public DataTemplate? OfficeDocumentTemplate { get; set; }

    public DataTemplate? OfficePresentationTemplate { get; set; }

    public DataTemplate? DatabaseTemplate { get; set; }

    public DataTemplate? XmlOrWebTemplate { get; set; }

    public DataTemplate? JsonOrDataTemplate { get; set; }

    public DataTemplate? GenericFileTemplate { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is not FileListItem f)
        {
            return base.SelectTemplate(item, container);
        }

        return f.GlyphKind switch
        {
            FileListGlyphKind.ParentUp => ParentUpTemplate,
            FileListGlyphKind.YellowFolder => YellowFolderTemplate,
            FileListGlyphKind.EmeraldArchiveBooks => EmeraldArchiveBooksTemplate,
            FileListGlyphKind.TextDocument => TextDocumentTemplate,
            FileListGlyphKind.ImageFile => ImageFileTemplate,
            FileListGlyphKind.VideoFile => VideoFileTemplate,
            FileListGlyphKind.AudioFile => AudioFileTemplate,
            FileListGlyphKind.CodeSource => CodeSourceTemplate,
            FileListGlyphKind.Executable => ExecutableTemplate,
            FileListGlyphKind.Pdf => PdfTemplate,
            FileListGlyphKind.OfficeSpreadsheet => OfficeSpreadsheetTemplate,
            FileListGlyphKind.OfficeDocument => OfficeDocumentTemplate,
            FileListGlyphKind.OfficePresentation => OfficePresentationTemplate,
            FileListGlyphKind.Database => DatabaseTemplate,
            FileListGlyphKind.XmlOrWeb => XmlOrWebTemplate,
            FileListGlyphKind.JsonOrData => JsonOrDataTemplate,
            _ => GenericFileTemplate,
        };
    }
}
