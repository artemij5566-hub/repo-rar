using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RepoRar.Setup;

internal static class Program
{
    private const string ProgId = "RepoRar.Archive";
    private const string ProductDirName = "RepoRar";
    private static readonly string[] AssociationExtensions =
        [".zip", ".7z", ".rar", ".tar", ".gz", ".tgz"];

    [STAThread]
    private static int Main()
    {
        try
        {
            RunInstall();
            MessageBox.Show(
                "Repo rar установлен в Program Files.\nАссоциации архивов и иконки зарегистрированы (HKLM).",
                "Repo rar — установка",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Repo rar — ошибка установки", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private static void RunInstall()
    {
        var asm = Assembly.GetExecutingAssembly();
        var resName = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith("RepoRarRelease.zip", StringComparison.Ordinal))
                      ?? throw new InvalidOperationException(
                          "Встроенный payload не найден. Соберите сначала проект RepoRar (Release), затем RepoRar.Setup.");

        using var stream = asm.GetManifestResourceStream(resName)
                       ?? throw new InvalidOperationException("Не удалось открыть встроенный ZIP.");

        var tempRoot = Path.Combine(Path.GetTempPath(), "RepoRarSetup_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        try
        {
            var zipPath = Path.Combine(tempRoot, "payload.zip");
            using (var fs = File.Create(zipPath))
            {
                stream.CopyTo(fs);
            }

            ZipFile.ExtractToDirectory(zipPath, tempRoot, overwriteFiles: true);

            var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            var dest = Path.Combine(programFiles, ProductDirName);
            Directory.CreateDirectory(dest);

            foreach (var file in Directory.EnumerateFiles(tempRoot, "*", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileName(file);
                if (string.Equals(name, "payload.zip", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                File.Copy(file, Path.Combine(dest, name), overwrite: true);
            }

            var exePath = Path.Combine(dest, "RepoRar.exe");
            if (!File.Exists(exePath))
            {
                throw new InvalidOperationException("В payload отсутствует RepoRar.exe.");
            }

            var icoPath = Path.Combine(dest, "RepoRar.ico");
            var iconRef = File.Exists(icoPath) ? $"\"{icoPath}\",0" : $"\"{exePath}\",0";

            RegisterMachineWide(exePath, iconRef);
            CreateShortcuts(exePath, dest);
        }
        finally
        {
            try
            {
                Directory.Delete(tempRoot, recursive: true);
            }
            catch
            {
                // ignore
            }
        }
    }

    private static void RegisterMachineWide(string exePath, string defaultIconRef)
    {
        using (var prog = Registry.LocalMachine.CreateSubKey($@"SOFTWARE\Classes\{ProgId}", true)
               ?? throw new InvalidOperationException("HKLM Classes"))
        {
            prog.SetValue(null, "Архив Repo rar");
            prog.SetValue("FriendlyTypeName", "Архив Repo rar");
            prog.SetValue("DefaultIcon", defaultIconRef);

            using var open = prog.CreateSubKey(@"shell\open", true);
            open.SetValue(null, "Открыть в Repo rar");
            using (var cmd = open.CreateSubKey("command", true))
            {
                cmd.SetValue(null, $"\"{exePath}\" \"%1\"");
            }

            using var extract = prog.CreateSubKey(@"shell\RepoRarExtract", true);
            extract.SetValue(null, "Распаковать через Repo rar");
            extract.SetValue("Icon", $"\"{exePath}\",0");
            using (var exCmd = extract.CreateSubKey("command", true))
            {
                exCmd.SetValue(null, $"\"{exePath}\" /extract \"%1\"");
            }
        }

        foreach (var ext in AssociationExtensions)
        {
            using var dot = Registry.LocalMachine.CreateSubKey($@"SOFTWARE\Classes\{ext}", true)
                            ?? throw new InvalidOperationException(ext);
            dot.SetValue(null, ProgId);

            var sfa = $@"SOFTWARE\Classes\SystemFileAssociations\{ext}\shell\RepoRarExtract";
            using (var k = Registry.LocalMachine.CreateSubKey(sfa, true))
            {
                k.SetValue(null, "Распаковать через Repo rar");
                k.SetValue("Icon", $"\"{exePath}\",0");
                using var c = k.CreateSubKey("command", true);
                c.SetValue(null, $"\"{exePath}\" /extract \"%1\"");
            }
        }
    }

    private static void CreateShortcuts(string exePath, string workingDir)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null)
        {
            return;
        }

        var shell = Activator.CreateInstance(shellType);
        if (shell is null)
        {
            return;
        }

        var t = shell.GetType();
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        var startMenu = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms),
            "Repo rar");
        Directory.CreateDirectory(startMenu);

        void Mk(string lnkPath)
        {
            var sc = t.InvokeMember(
                "CreateShortcut",
                System.Reflection.BindingFlags.InvokeMethod,
                null,
                shell,
                [lnkPath])!;
            sc.GetType().InvokeMember("TargetPath", System.Reflection.BindingFlags.SetProperty, null, sc, [exePath]);
            sc.GetType().InvokeMember("WorkingDirectory", System.Reflection.BindingFlags.SetProperty, null, sc, [workingDir]);
            sc.GetType().InvokeMember("IconLocation", System.Reflection.BindingFlags.SetProperty, null, sc, [$"{exePath},0"]);
            sc.GetType().InvokeMember("Description", System.Reflection.BindingFlags.SetProperty, null, sc, ["Repo rar"]);
            sc.GetType().InvokeMember("Save", System.Reflection.BindingFlags.InvokeMethod, null, sc, null);
        }

        Mk(Path.Combine(desktop, "Repo rar.lnk"));
        Mk(Path.Combine(startMenu, "Repo rar.lnk"));
    }
}
