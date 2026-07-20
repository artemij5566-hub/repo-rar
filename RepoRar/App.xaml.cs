using System.IO;
using System.Windows;
using RepoRar.Services;

namespace RepoRar;

public partial class App : Application
{
    /// <summary>Путь из контекстного меню (<c>/extract "%1"</c>), обрабатывается после загрузки главного окна.</summary>
    internal static string? PendingShellExtract { get; private set; }

    /// <summary>Открыть архив из ассоциации (двойной щелчок по .zip / .rar и т.д.).</summary>
    internal static string? PendingOpenArchive { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        PendingShellExtract = ParseShellExtractArgument(e.Args);
        if (PendingShellExtract is null)
        {
            PendingOpenArchive = ParseOpenArchiveArgument(e.Args);
        }

        var main = new MainWindow();
        MainWindow = main;
        main.Show();
    }

    internal static void ClearPendingShellExtract() => PendingShellExtract = null;

    internal static void ClearPendingOpenArchive() => PendingOpenArchive = null;

    private static string? ParseShellExtractArgument(string[]? args)
    {
        if (args is null || args.Length == 0)
        {
            return null;
        }

        for (var i = 0; i < args.Length; i++)
        {
            if (string.Equals(args[i], "/extract", StringComparison.OrdinalIgnoreCase)
                || string.Equals(args[i], "-extract", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    return args[i + 1].Trim().Trim('"');
                }
            }
        }

        return null;
    }

    private static string? ParseOpenArchiveArgument(string[]? args)
    {
        if (args is null || args.Length == 0)
        {
            return null;
        }

        foreach (var raw in args)
        {
            var a = raw.Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(a))
            {
                continue;
            }

            if (a.StartsWith('/') || a.StartsWith('-'))
            {
                continue;
            }

            if (!File.Exists(a))
            {
                continue;
            }

            if (ArchiveService.IsSupportedArchiveExtension(a))
            {
                return Path.GetFullPath(a);
            }
        }

        return null;
    }
}
