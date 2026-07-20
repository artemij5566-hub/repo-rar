using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;

namespace RepoRar.ViewModels;

public sealed partial class FolderTreeNodeViewModel : ObservableObject
{
    public FolderTreeNodeViewModel(string fullPath, string header, bool isDriveRoot = false)
    {
        FullPath = fullPath;
        Header = header;
        IsDriveRoot = isDriveRoot;
    }

    public string FullPath { get; }
    public string Header { get; }
    public bool IsDriveRoot { get; }

    public ObservableCollection<FolderTreeNodeViewModel> Children { get; } = new();

    public bool ChildrenLoaded { get; set; }

    [ObservableProperty]
    private bool isExpanded;

    partial void OnIsExpandedChanged(bool value)
    {
        if (value && !ChildrenLoaded && !string.IsNullOrEmpty(FullPath))
        {
            LoadChildren();
        }
    }

    private void LoadChildren()
    {
        Children.Clear();
        try
        {
            if (!Directory.Exists(FullPath))
            {
                ChildrenLoaded = true;
                return;
            }

            foreach (var dir in Directory.EnumerateDirectories(FullPath).OrderBy(d => d))
            {
                Children.Add(new FolderTreeNodeViewModel(dir, Path.GetFileName(dir)));
            }
        }
        catch
        {
            // ignore access errors in tree
        }

        ChildrenLoaded = true;
    }
}
