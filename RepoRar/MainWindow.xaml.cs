using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using CommunityToolkit.Mvvm.Input;
using RepoRar.Models;
using RepoRar.ViewModels;

namespace RepoRar;

public partial class MainWindow : Window
{
    private readonly DropShadowEffect _panelActiveGlow = new()
    {
        Color = Color.FromArgb(0xCC, 0x00, 0xE6, 0x76),
        BlurRadius = 22,
        ShadowDepth = 0,
        Opacity = 0.58,
    };

    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
        Loaded += MainWindow_OnLoaded;
    }

    private async void MainWindow_OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            HighlightFilePanel();
            if (DataContext is not MainViewModel vm)
            {
                return;
            }

            if (App.PendingShellExtract is { } pending)
            {
                App.ClearPendingShellExtract();
                await vm.RunShellExtractForPathAsync(pending).ConfigureAwait(true);
                return;
            }

            if (App.PendingOpenArchive is { } openPath)
            {
                App.ClearPendingOpenArchive();
                vm.OpenArchiveFromPath(openPath);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"OnLoaded error: {ex.Message}");
        }
    }

    private void MainWindow_OnPreviewGotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (e.NewFocus is not DependencyObject d)
        {
            return;
        }

        if (IsDescendantOf(d, FileListView))
        {
            HighlightFilePanel();
        }
        else if (IsDescendantOf(d, FolderTree))
        {
            HighlightTreePanel();
        }
        else
        {
            ClearPanelGlow();
        }
    }

    private void HighlightFilePanel()
    {
        FilePanelChrome.Effect = _panelActiveGlow;
        TreePanelChrome.Effect = null;
    }

    private void HighlightTreePanel()
    {
        TreePanelChrome.Effect = _panelActiveGlow;
        FilePanelChrome.Effect = null;
    }

    private void ClearPanelGlow()
    {
        FilePanelChrome.Effect = null;
        TreePanelChrome.Effect = null;
    }

    private static bool IsDescendantOf(DependencyObject? node, DependencyObject? ancestor)
    {
        while (node is not null)
        {
            if (ReferenceEquals(node, ancestor))
            {
                return true;
            }

            node = VisualTreeHelper.GetParent(node);
        }

        return false;
    }

    private void ListView_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm && sender is ListView lv)
        {
            vm.UpdateSelection(lv.SelectedItems.Cast<FileListItem>());
        }
    }

    private async void ListView_OnKeyDown(object sender, KeyEventArgs e)
    {
        try
        {
            if (e.Key != Key.Enter)
            {
                return;
            }

            if (DataContext is not MainViewModel vm || sender is not ListView lv || lv.SelectedItem is not FileListItem item)
            {
                return;
            }

            e.Handled = true;
            if (vm.OpenItemCommand is IAsyncRelayCommand asyncRelay)
            {
                await asyncRelay.ExecuteAsync(item);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"ListView_OnKeyDown error: {ex.Message}");
        }
    }

    private async void ListView_OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        try
        {
            if (DataContext is not MainViewModel vm || sender is not ListView lv || lv.SelectedItem is not FileListItem item)
            {
                return;
            }

            if (vm.OpenItemCommand is IAsyncRelayCommand asyncRelay)
            {
                await asyncRelay.ExecuteAsync(item);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"ListView_OnMouseDoubleClick error: {ex.Message}");
        }
    }

    private void TreeView_OnSelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is MainViewModel vm && e.NewValue is FolderTreeNodeViewModel node)
        {
            vm.OpenTreeFolderCommand.Execute(node);
        }
    }

    private void Window_PreviewDragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private async void Window_Drop(object sender, DragEventArgs e)
    {
        try
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                return;
            }

            if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths || DataContext is not MainViewModel vm)
            {
                return;
            }

            await vm.HandleDroppedPathsAsync(paths);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Window_Drop error: {ex.Message}");
        }
    }
}
