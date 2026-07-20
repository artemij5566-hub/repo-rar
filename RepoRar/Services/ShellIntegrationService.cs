using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace RepoRar.Services;

public sealed class ShellIntegrationService : IShellIntegrationService
{
    public const string ProgId = "RepoRar.Archive";
    public const string ContextMenuVerbKey = "RepoRarExtract";

    public string GetSuggestedContextMenuCommand()
    {
        var exe = GetExecutablePath();
        return $"\"{exe}\" /extract \"%1\"";
    }

    public Task<ShellIntegrationResult> TryRegisterWindowsIntegrationAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(
            () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var exe = GetExecutablePath();
                    RegisterProgId(exe);
                    RegisterContextMenus(exe);
                    RegisterExtensionDefaults();
                    return new ShellIntegrationResult(true, "Интеграция зарегистрирована для текущего пользователя (HKCU).");
                }
                catch (Exception ex)
                {
                    return new ShellIntegrationResult(false, ex.Message);
                }
            },
            cancellationToken);
    }

    public Task<ShellIntegrationResult> TryUnregisterWindowsIntegrationAsync(CancellationToken cancellationToken = default)
    {
        return Task.Run(
            () =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    UnregisterContextMenus();
                    UnregisterExtensionDefaults();
                    Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + ProgId, throwOnMissingSubKey: false);
                    return new ShellIntegrationResult(true, "Записи Repo rar удалены из HKCU.");
                }
                catch (Exception ex)
                {
                    return new ShellIntegrationResult(false, ex.Message);
                }
            },
            cancellationToken);
    }

    private static void RegisterProgId(string exe)
    {
        var ico = Path.Combine(Path.GetDirectoryName(exe) ?? string.Empty, "RepoRar.ico");
        var defaultIcon = File.Exists(ico) ? $"\"{ico}\",0" : $"\"{exe}\",0";

        using var root = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ProgId}", true)
                         ?? throw new InvalidOperationException("Не удалось создать ProgId.");
        root.SetValue(null, "Архив Repo rar");
        root.SetValue("FriendlyTypeName", "Архив Repo rar");
        root.SetValue("DefaultIcon", defaultIcon);

        using var open = root.CreateSubKey(@"shell\open", true)
                       ?? throw new InvalidOperationException("shell\\open");
        open.SetValue(null, "Открыть в Repo rar");
        using var cmd = open.CreateSubKey("command", true)
                        ?? throw new InvalidOperationException("command");
        cmd.SetValue(null, $"\"{exe}\" \"%1\"");
    }

    private static void RegisterContextMenus(string exe)
    {
        foreach (var ext in ArchiveService.SupportedArchiveExtensions)
        {
            var basePath = $@"Software\Classes\SystemFileAssociations\{ext}\shell\{ContextMenuVerbKey}";
            using var k = Registry.CurrentUser.CreateSubKey(basePath, true)
                          ?? throw new InvalidOperationException(basePath);
            k.SetValue(null, "Распаковать через Repo rar");
            k.SetValue("Icon", $"\"{exe}\",0");
            using var cmd = Registry.CurrentUser.CreateSubKey(basePath + @"\command", true)
                            ?? throw new InvalidOperationException(basePath + "\\command");
            cmd.SetValue(null, $"\"{exe}\" /extract \"%1\"");
        }
    }

    private static void RegisterExtensionDefaults()
    {
        foreach (var ext in ArchiveService.SupportedArchiveExtensions)
        {
            using var dot = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{ext}", true)
                            ?? throw new InvalidOperationException(ext);
            dot.SetValue(null, ProgId);
        }
    }

    private static void UnregisterContextMenus()
    {
        foreach (var ext in ArchiveService.SupportedArchiveExtensions)
        {
            var path = $@"Software\Classes\SystemFileAssociations\{ext}\shell\{ContextMenuVerbKey}";
            Registry.CurrentUser.DeleteSubKeyTree(path, throwOnMissingSubKey: false);
        }
    }

    private static void UnregisterExtensionDefaults()
    {
        foreach (var ext in ArchiveService.SupportedArchiveExtensions)
        {
            using var dot = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{ext}", true);
            if (dot is null)
            {
                continue;
            }

            var def = dot.GetValue(string.Empty) as string;
            if (string.Equals(def, ProgId, StringComparison.OrdinalIgnoreCase))
            {
                dot.DeleteValue(string.Empty, throwOnMissingValue: false);
            }
        }
    }

    private static string GetExecutablePath()
    {
        var exe = Process.GetCurrentProcess().MainModule?.FileName;
        if (string.IsNullOrEmpty(exe))
        {
            exe = typeof(ShellIntegrationService).Assembly.Location;
        }

        exe = Path.ChangeExtension(exe, ".exe");
        if (!File.Exists(exe))
        {
            exe = Process.GetCurrentProcess().MainModule?.FileName ?? exe;
        }

        return exe;
    }
}
