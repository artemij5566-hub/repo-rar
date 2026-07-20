using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using RepoRar.Models;
using RepoRar.Services;
using RepoRar.Views;

namespace RepoRar.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly IArchiveService _archiveService;
    private readonly IScannerService _scannerService;
    private readonly IReputationScanService _reputationScanService;
    private readonly IShellIntegrationService _shellIntegration;
    private IReadOnlyList<string> _selectedPaths = Array.Empty<string>();
    private IReadOnlyList<ArchiveEntryRow> _archiveFullRows = Array.Empty<ArchiveEntryRow>();

    public MainViewModel()
        : this(new ArchiveService(), new ScannerService(), new ReputationScanService(), new ShellIntegrationService())
    {
    }

    public MainViewModel(
        IArchiveService archiveService,
        IScannerService scannerService,
        IReputationScanService reputationScanService,
        IShellIntegrationService shellIntegration)
    {
        _archiveService = archiveService;
        _scannerService = scannerService;
        _reputationScanService = reputationScanService;
        _shellIntegration = shellIntegration;
        BuildDriveTree();
        ExpandSystemDriveInTree();
        _ = RefreshListAsync();
    }

    private static string GetSystemDriveRoot()
    {
        var root = Path.GetPathRoot(Environment.SystemDirectory);
        if (!string.IsNullOrEmpty(root))
        {
            return root;
        }

        var drive = Environment.GetEnvironmentVariable("SystemDrive");
        return string.IsNullOrEmpty(drive) ? "C:\\" : drive.TrimEnd('\\') + "\\";
    }

    private void ExpandSystemDriveInTree()
    {
        var sys = GetSystemDriveRoot();
        foreach (var node in TreeRoots)
        {
            if (string.Equals(
                    Path.TrimEndingDirectorySeparator(node.FullPath),
                    Path.TrimEndingDirectorySeparator(sys),
                    StringComparison.OrdinalIgnoreCase))
            {
                node.IsExpanded = true;
                return;
            }
        }

        if (TreeRoots.Count > 0)
        {
            TreeRoots[0].IsExpanded = true;
        }
    }

    public ObservableCollection<FileListItem> ListItems { get; } = new();

    public ObservableCollection<FolderTreeNodeViewModel> TreeRoots { get; } = new();

    [ObservableProperty]
    private string currentPath = GetSystemDriveRoot();

    [ObservableProperty]
    private string? openArchivePath;

    /// <summary>Префикс пути внутри архива (слэши «/», с завершающим / для не-корня).</summary>
    [ObservableProperty]
    private string archiveInternalPrefix = string.Empty;

    [ObservableProperty]
    private string statusMessage = "Готово";

    [ObservableProperty]
    private FileListItem? selectedListItem;

    public bool IsArchiveMode => !string.IsNullOrEmpty(OpenArchivePath);

    /// <summary>Строка адреса: папка на диске или «архив › внутренняя папка».</summary>
    public string ExplorerAddress
    {
        get =>
            IsArchiveMode
                ? FormatArchiveAddress(OpenArchivePath!, ArchiveInternalPrefix)
                : CurrentPath;
        set
        {
            if (!IsArchiveMode)
            {
                CurrentPath = value;
            }
        }
    }

    public bool IsFilesystemMode => !IsArchiveMode;

    partial void OnOpenArchivePathChanged(string? value)
    {
        OnPropertyChanged(nameof(IsArchiveMode));
        OnPropertyChanged(nameof(IsFilesystemMode));
        OnPropertyChanged(nameof(ExplorerAddress));
        if (string.IsNullOrEmpty(value))
        {
            ArchiveInternalPrefix = string.Empty;
            _archiveFullRows = Array.Empty<ArchiveEntryRow>();
            _ = RefreshListAsync();
        }
        else
        {
            ArchiveInternalPrefix = string.Empty;
            _archiveFullRows = Array.Empty<ArchiveEntryRow>();
            ListItems.Clear();
            StatusMessage = "Чтение архива…";
            _ = LoadArchiveContentsAsync();
        }
    }

    partial void OnCurrentPathChanged(string value)
    {
        OnPropertyChanged(nameof(ExplorerAddress));
        if (IsArchiveMode)
        {
            return;
        }

        _ = RefreshListAsync();
    }

    partial void OnArchiveInternalPrefixChanged(string value)
    {
        OnPropertyChanged(nameof(ExplorerAddress));
        if (IsArchiveMode)
        {
            RefreshArchiveListFromMemory();
        }
    }

    public void UpdateSelection(IEnumerable<FileListItem> items) =>
        _selectedPaths = items.Select(i => i.FullPath).ToList();

    private void BuildDriveTree()
    {
        TreeRoots.Clear();
        foreach (var di in DriveInfo.GetDrives().Where(d => d.IsReady))
        {
            TreeRoots.Add(new FolderTreeNodeViewModel(di.RootDirectory.FullName, di.Name, isDriveRoot: true));
        }
    }

    [RelayCommand]
    private async Task RefreshListAsync()
    {
        if (IsArchiveMode)
        {
            await LoadArchiveContentsAsync().ConfigureAwait(true);
            return;
        }

        ListItems.Clear();
        try
        {
            if (!Directory.Exists(CurrentPath))
            {
                StatusMessage = "Папка недоступна.";
                return;
            }

            var parent = Directory.GetParent(CurrentPath);
            if (parent is not null)
            {
                ListItems.Add(
                    new FileListItem
                    {
                        Name = "..",
                        FullPath = parent.FullName,
                        Size = 0,
                        Type = "Вверх",
                        Modified = parent.LastWriteTime,
                        IsDirectory = true,
                        IsParentPlaceholder = true,
                        IsSupportedArchive = false,
                        GlyphKind = FileGlyphResolver.ForFileSystem(true, true, "..", false),
                    });
            }

            foreach (var dir in Directory.EnumerateDirectories(CurrentPath).OrderBy(d => d))
            {
                var di = new DirectoryInfo(dir);
                ListItems.Add(
                    new FileListItem
                    {
                        Name = di.Name,
                        FullPath = di.FullName,
                        Size = 0,
                        Type = "Папка",
                        Modified = di.LastWriteTime,
                        IsDirectory = true,
                        IsSupportedArchive = false,
                        GlyphKind = FileGlyphResolver.ForFileSystem(false, true, di.Name, false),
                    });
            }

            foreach (var file in Directory.EnumerateFiles(CurrentPath).OrderBy(f => f))
            {
                var fi = new FileInfo(file);
                var isArch = ArchiveService.IsSupportedArchiveExtension(fi.Name);
                var typeLabel = isArch ? "Архив" : "Файл";
                ListItems.Add(
                    new FileListItem
                    {
                        Name = fi.Name,
                        FullPath = fi.FullName,
                        Size = fi.Length,
                        Type = typeLabel,
                        Modified = fi.LastWriteTime,
                        IsDirectory = false,
                        IsSupportedArchive = isArch,
                        GlyphKind = FileGlyphResolver.ForFileSystem(false, false, fi.Name, isArch),
                    });
            }

            StatusMessage = $"Папка: {CurrentPath}";
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    private async Task LoadArchiveContentsAsync()
    {
        if (string.IsNullOrEmpty(OpenArchivePath))
        {
            return;
        }

        try
        {
            _archiveFullRows = await _archiveService
                .ListArchiveEntriesAsync(OpenArchivePath)
                .ConfigureAwait(true);
            RefreshArchiveListFromMemory();
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
        }
    }

    private void RefreshArchiveListFromMemory()
    {
        if (string.IsNullOrEmpty(OpenArchivePath))
        {
            return;
        }

        ListItems.Clear();
        var prefix = NormalizeInternalPrefix(ArchiveInternalPrefix);
        if (!string.IsNullOrEmpty(prefix))
        {
            ListItems.Add(
                new FileListItem
                {
                    Name = "..",
                    FullPath = GetParentInternalPrefix(prefix),
                    Size = 0,
                    Type = "Вверх",
                    Modified = DateTime.MinValue,
                    IsDirectory = true,
                    IsParentPlaceholder = true,
                    IsArchiveVirtualDirectory = false,
                    IsSupportedArchive = false,
                    GlyphKind = FileGlyphResolver.ForArchiveEntry(true, false, "..", false),
                });
        }

        foreach (var row in BuildVirtualArchiveItems(_archiveFullRows, prefix))
        {
            ListItems.Add(row);
        }

        var tail = string.IsNullOrEmpty(prefix) ? string.Empty : " ▸ " + prefix.TrimEnd('/').Replace('/', '\\');
        StatusMessage = $"Архив: {OpenArchivePath}{tail}";
    }

    [RelayCommand]
    private void NavigateTo(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        if (IsArchiveMode)
        {
            return;
        }

        var full = Path.GetFullPath(path);
        if (Directory.Exists(full))
        {
            CurrentPath = full;
            _ = RefreshListAsync();
        }
    }

    [RelayCommand]
    private void OpenTreeFolder(FolderTreeNodeViewModel? node)
    {
        if (node is null || IsArchiveMode)
        {
            return;
        }

        CurrentPath = node.FullPath;
        _ = RefreshListAsync();
    }

    [RelayCommand]
    private async Task OpenItemAsync(FileListItem? item)
    {
        if (item is null)
        {
            return;
        }

        if (item.IsDirectory)
        {
            if (IsArchiveMode)
            {
                if (item.IsParentPlaceholder)
                {
                    ArchiveInternalPrefix = NormalizeInternalPrefix(item.FullPath);
                }
                else if (item.IsArchiveVirtualDirectory)
                {
                    ArchiveInternalPrefix = NormalizeInternalPrefix(item.FullPath);
                }

                return;
            }

            CurrentPath = item.FullPath;
            await RefreshListAsync().ConfigureAwait(true);
            return;
        }

        if (!IsArchiveMode && _archiveService.IsArchivePath(item.FullPath) && File.Exists(item.FullPath))
        {
            OpenArchivePath = item.FullPath;
        }
    }

    [RelayCommand]
    private async Task OpenArchiveDialogAsync()
    {
        var dlg = new OpenFileDialog
        {
            Filter = "Архивы|*.zip;*.7z;*.rar;*.tar;*.gz;*.tgz|Все файлы|*.*",
            Title = "Открыть архив",
        };

        if (dlg.ShowDialog() == true)
        {
            OpenArchivePath = dlg.FileName;
        }
    }

    [RelayCommand]
    private void CloseArchive()
    {
        OpenArchivePath = null;
        _ = RefreshListAsync();
    }

    [RelayCommand]
    private async Task ExtractAsync()
    {
        if (string.IsNullOrEmpty(OpenArchivePath))
        {
            MessageBox.Show("Сначала откройте архив.", "Repo rar", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var folderDlg = new OpenFolderDialog
        {
            Title = "Папка для распаковки",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        };

        if (folderDlg.ShowDialog() != true)
        {
            return;
        }

        var destFolder = folderDlg.FolderName;

        IReadOnlyList<string>? keys = null;
        if (_selectedPaths.Count > 0)
        {
            var built = BuildExtractKeysFromSelection();
            if (built.Count == 0)
            {
                MessageBox.Show(
                    "Не удалось извлечь выбранное: выберите файлы или папки внутри архива.",
                    "Repo rar",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            keys = built;
        }

        await RunProgressWindowAsync(
            "Распаковка",
            async (progress, ct) =>
                await _archiveService
                    .ExtractArchiveAsync(OpenArchivePath, destFolder, keys, progress, ct)
                    .ConfigureAwait(true));

        StatusMessage = "Распаковка завершена.";
    }

    [RelayCommand]
    private async Task AddToArchiveAsync()
    {
        if (IsArchiveMode)
        {
            MessageBox.Show("Создание архива из режима просмотра архива не поддерживается в MVP.", "Repo rar");
            return;
        }

        var paths = _selectedPaths.Count > 0 ? _selectedPaths : new[] { CurrentPath }.ToList();
        if (paths.Count == 0)
        {
            MessageBox.Show("Выберите файлы или папки в списке.", "Repo rar");
            return;
        }

        var dlg = new SaveFileDialog
        {
            Filter = "ZIP|*.zip|7-Zip|*.7z",
            DefaultExt = ".zip",
            FileName = "Новый_архив.zip",
        };

        if (dlg.ShowDialog() != true)
        {
            return;
        }

        var fmt = dlg.FileName.EndsWith(".7z", StringComparison.OrdinalIgnoreCase)
            ? ArchiveWriteFormat.SevenZip
            : ArchiveWriteFormat.Zip;

        await RunProgressWindowAsync(
            "Создание архива",
            async (progress, ct) =>
                await _archiveService
                    .CreateArchiveAsync(paths, dlg.FileName, fmt, progress, ct)
                    .ConfigureAwait(true));

        StatusMessage = $"Архив создан: {dlg.FileName}";
        await RefreshListAsync().ConfigureAwait(true);
    }

    [RelayCommand]
    private async Task TestArchiveAsync()
    {
        var path = OpenArchivePath;
        if (string.IsNullOrEmpty(path))
        {
            var dlg = new OpenFileDialog { Filter = "Архивы|*.zip;*.7z;*.rar|Все|*.*" };
            if (dlg.ShowDialog() != true)
            {
                return;
            }

            path = dlg.FileName;
        }

        await RunProgressWindowAsync(
            "Проверка",
            async (progress, ct) =>
                await _archiveService.TestArchiveAsync(path!, progress, ct).ConfigureAwait(true));

        StatusMessage = "Проверка архива завершена.";
    }

    [RelayCommand]
    private async Task ScanArchiveAsync()
    {
        var path = OpenArchivePath;
        if (string.IsNullOrEmpty(path))
        {
            var dlg = new OpenFileDialog { Filter = "Файлы|*.*" };
            if (dlg.ShowDialog() != true)
            {
                return;
            }

            path = dlg.FileName;
        }

        StatusMessage = "Сканирование…";
        var r = await _scannerService.ScanPathAsync(path!, ScanMode.WindowsDefender).ConfigureAwait(true);
        MessageBox.Show(r.Summary, r.Success ? "Repo rar — сканирование" : "Repo rar — ошибка", MessageBoxButton.OK, r.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
        StatusMessage = "Готово";
    }

    [RelayCommand]
    private async Task ScanCloudReputationAsync()
    {
        var path = OpenArchivePath;
        if (string.IsNullOrEmpty(path))
        {
            var dlg = new OpenFileDialog { Filter = "Файлы|*.*" };
            if (dlg.ShowDialog() != true)
            {
                return;
            }

            path = dlg.FileName;
        }

        StatusMessage = "Облачная проверка…";
        var r = await _reputationScanService.LookupFileAsync(path!, CancellationToken.None).ConfigureAwait(true);
        MessageBox.Show(
            r.Summary,
            r.Success ? "Repo rar — репутация" : "Repo rar — репутация",
            MessageBoxButton.OK,
            r.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
        StatusMessage = "Готово";
    }

    /// <summary>Открытие архива из ассоциации Windows (<c>"%1"</c>).</summary>
    public void OpenArchiveFromPath(string fullPath)
    {
        var p = Path.GetFullPath(fullPath.Trim('"', ' '));
        if (!File.Exists(p) || !_archiveService.IsArchivePath(p))
        {
            MessageBox.Show("Не удалось открыть файл как архив.", "Repo rar", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        OpenArchivePath = p;
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        if (IsArchiveMode)
        {
            MessageBox.Show("Удаление из архива в MVP не реализовано.", "Repo rar");
            return;
        }

        if (_selectedPaths.Count == 0)
        {
            return;
        }

        if (MessageBox.Show(
                "Удалить выбранные элементы безвозвратно?",
                "Repo rar",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        foreach (var p in _selectedPaths)
        {
            try
            {
                if (File.Exists(p))
                {
                    File.Delete(p);
                }
                else if (Directory.Exists(p))
                {
                    Directory.Delete(p, recursive: true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Repo rar");
            }
        }

        _ = RefreshListAsync();
    }

    public async Task HandleDroppedPathsAsync(IEnumerable<string> paths)
    {
        var list = paths.Where(p => File.Exists(p) || Directory.Exists(p)).Distinct().ToList();
        if (list.Count == 0)
        {
            return;
        }

        if (list.Count == 1 && _archiveService.IsArchivePath(list[0]))
        {
            OpenArchivePath = list[0];
            return;
        }

        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var name = $"RepoRar_quick_{DateTime.Now:yyyyMMdd_HHmmss}.zip";
        var dest = Path.Combine(desktop, name);

        await RunProgressWindowAsync(
            "Быстрый ZIP",
            async (progress, ct) =>
                await _archiveService
                    .CreateArchiveAsync(list, dest, ArchiveWriteFormat.Zip, progress, ct)
                    .ConfigureAwait(true));

        StatusMessage = $"Создан архив: {dest}";
    }

    /// <summary>Распаковка из контекстного меню Windows (<c>/extract</c>).</summary>
    public async Task RunShellExtractForPathAsync(string path)
    {
        var full = Path.GetFullPath(path.Trim('"', ' '));
        if (!File.Exists(full))
        {
            MessageBox.Show($"Файл не найден:\n{full}", "Repo rar", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!_archiveService.IsArchivePath(full))
        {
            MessageBox.Show("Repo rar может распаковать только поддерживаемые архивы.", "Repo rar", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var folderDlg = new OpenFolderDialog
        {
            Title = "Папка для распаковки",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        };

        if (folderDlg.ShowDialog() != true)
        {
            return;
        }

        await RunProgressWindowAsync(
            "Распаковка",
            async (progress, ct) =>
                await _archiveService
                    .ExtractArchiveAsync(full, folderDlg.FolderName, null, progress, ct)
                    .ConfigureAwait(true));

        StatusMessage = $"Распаковано: {full}";
    }

    [RelayCommand]
    private async Task RegisterWindowsIntegrationAsync()
    {
        var r = MessageBox.Show(
            "Будет выполнена запись в реестр текущего пользователя (HKCU):\n" +
            "• пункт контекстного меню «Распаковать через Repo rar» для поддерживаемых типов;\n" +
            "• иконка и открытие по двойному щелчку (Repo rar станет обработчиком по умолчанию для этих расширений).\n\n" +
            "Продолжить?",
            "Repo rar — интеграция с Windows",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (r != MessageBoxResult.Yes)
        {
            return;
        }

        var result = await _shellIntegration.TryRegisterWindowsIntegrationAsync().ConfigureAwait(true);
        MessageBox.Show(result.Message, result.Success ? "Repo rar" : "Ошибка", MessageBoxButton.OK, result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    [RelayCommand]
    private async Task UnregisterWindowsIntegrationAsync()
    {
        var result = await _shellIntegration.TryUnregisterWindowsIntegrationAsync().ConfigureAwait(true);
        MessageBox.Show(result.Message, result.Success ? "Repo rar" : "Ошибка", MessageBoxButton.OK, result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    private List<string> BuildExtractKeysFromSelection()
    {
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in _selectedPaths)
        {
            var item = ListItems.FirstOrDefault(i => string.Equals(i.FullPath, p, StringComparison.OrdinalIgnoreCase));
            if (item is null || item.IsParentPlaceholder)
            {
                continue;
            }

            if (item.IsArchiveVirtualDirectory)
            {
                var folderPrefix = NormalizeInternalPrefix(item.FullPath);
                foreach (var row in _archiveFullRows.Where(r => !r.IsDirectory && !string.IsNullOrEmpty(r.Key)))
                {
                    var nk = NormalizeEntryKey(row.Key!);
                    if (nk.StartsWith(folderPrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        keys.Add(row.Key!);
                    }
                }
            }
            else if (!item.IsDirectory)
            {
                keys.Add(item.FullPath);
            }
        }

        return keys.ToList();
    }

    private static string NormalizeInternalPrefix(string? p)
    {
        if (string.IsNullOrWhiteSpace(p))
        {
            return string.Empty;
        }

        var s = p.Replace('\\', '/').Trim('/');
        return s.Length == 0 ? string.Empty : s + "/";
    }

    private static string GetParentInternalPrefix(string currentPrefixNormalizedWithSlash)
    {
        var p = currentPrefixNormalizedWithSlash.Replace('\\', '/');
        if (p.Length > 0 && !p.EndsWith("/", StringComparison.Ordinal))
        {
            p += "/";
        }

        p = p.TrimEnd('/');
        if (p.Length == 0)
        {
            return string.Empty;
        }

        var i = p.LastIndexOf('/');
        return i < 0 ? string.Empty : p.Substring(0, i + 1);
    }

    private static string FormatArchiveAddress(string archivePath, string internalPrefixRaw)
    {
        var tail = NormalizeInternalPrefix(internalPrefixRaw).Replace('/', '\\').TrimEnd('\\');
        return string.IsNullOrEmpty(tail) ? archivePath : $"{archivePath}  ›  {tail}";
    }

    private static string NormalizeEntryKey(string key) => (key ?? string.Empty).Replace('\\', '/');

    private static DateTime? MaxDateMod(DateTime? a, DateTime? b)
    {
        if (!a.HasValue)
        {
            return b;
        }

        if (!b.HasValue)
        {
            return a;
        }

        return a.Value > b.Value ? a : b;
    }

    private static void AccumulateVirtualParts(
        string relativePath,
        ArchiveEntryRow row,
        Dictionary<string, DateTime?> dirs,
        Dictionary<string, ArchiveEntryRow> files)
    {
        var rel = relativePath.TrimStart('/');
        if (string.IsNullOrEmpty(rel))
        {
            return;
        }

        var slash = rel.IndexOf('/');
        if (slash < 0)
        {
            if (row.IsDirectory)
            {
                var dname = rel.TrimEnd('/');
                if (!string.IsNullOrEmpty(dname))
                {
                    dirs[dname] = MaxDateMod(dirs.GetValueOrDefault(dname), row.Modified);
                }
            }
            else
            {
                files[rel] = row;
            }

            return;
        }

        var dnameDir = rel.Substring(0, slash);
        if (string.IsNullOrEmpty(dnameDir))
        {
            return;
        }

        dirs[dnameDir] = MaxDateMod(dirs.GetValueOrDefault(dnameDir), row.Modified);
    }

    private static IEnumerable<FileListItem> BuildVirtualArchiveItems(IReadOnlyList<ArchiveEntryRow> all, string prefixNormalized)
    {
        var prefix = prefixNormalized.Replace('\\', '/');
        if (prefix.Length > 0 && !prefix.EndsWith("/", StringComparison.Ordinal))
        {
            prefix += "/";
        }

        var dirs = new Dictionary<string, DateTime?>(StringComparer.OrdinalIgnoreCase);
        var files = new Dictionary<string, ArchiveEntryRow>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in all)
        {
            var fullKey = NormalizeEntryKey(row.Key ?? string.Empty).TrimEnd('/');
            if (string.IsNullOrEmpty(fullKey))
            {
                continue;
            }

            if (prefix.Length > 0)
            {
                if (!fullKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (fullKey.Length <= prefix.Length)
                {
                    continue;
                }

                var rel = fullKey.Substring(prefix.Length).TrimStart('/');
                AccumulateVirtualParts(rel, row, dirs, files);
            }
            else
            {
                AccumulateVirtualParts(fullKey, row, dirs, files);
            }
        }

        foreach (var d in dirs.OrderBy(x => x.Key))
        {
            var mod = d.Value ?? DateTime.MinValue;
            yield return new FileListItem
            {
                Name = d.Key,
                FullPath = prefix + d.Key + "/",
                Size = 0,
                Type = "Папка",
                Modified = mod,
                IsDirectory = true,
                IsArchiveVirtualDirectory = true,
                IsSupportedArchive = false,
                GlyphKind = FileGlyphResolver.ForArchiveEntry(false, true, d.Key, false),
            };
        }

        foreach (var kv in files.OrderBy(x => x.Key))
        {
            var r = kv.Value;
            var name = kv.Key;
            var isArch = !r.IsDirectory && ArchiveService.IsSupportedArchiveExtension(name);
            yield return new FileListItem
            {
                Name = name,
                FullPath = r.Key,
                Size = r.Size,
                Type = r.IsDirectory ? "Папка" : (isArch ? "Архив" : "Файл"),
                Modified = r.Modified ?? DateTime.MinValue,
                IsDirectory = r.IsDirectory,
                IsArchiveVirtualDirectory = false,
                IsSupportedArchive = isArch,
                GlyphKind = FileGlyphResolver.ForArchiveEntry(false, r.IsDirectory, name, isArch),
            };
        }
    }

    private static async Task RunProgressWindowAsync(
        string windowTitle,
        Func<IProgress<ArchiveProgressInfo>, CancellationToken, Task> work)
    {
        var owner = Application.Current?.MainWindow;
        var win = new ProgressWindow { Owner = owner, Title = windowTitle };
        var vm = new ProgressViewModel();
        win.DataContext = vm;
        vm.Title = windowTitle;
        win.Show();
        var progress = new Progress<ArchiveProgressInfo>(vm.ApplyProgress);
        try
        {
            await work(progress, CancellationToken.None).ConfigureAwait(true);
        }
        finally
        {
            win.Close();
        }
    }
}
