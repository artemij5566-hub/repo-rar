using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace RepoRar.Services;

public sealed class ScannerService : IScannerService
{
    private static readonly string[] MpCmdRunCandidates =
    [
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "Windows Defender",
            "MpCmdRun.exe"),
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "Windows Defender",
            "MpCmdRun.exe"),
    ];

    public async Task<ScanResult> ScanPathAsync(
        string path,
        ScanMode mode,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(path))
        {
            return new ScanResult(false, "Файл не найден для проверки.", null);
        }

        if (mode == ScanMode.Sha256HashOnly)
        {
            return await ComputeHashSummaryAsync(path, cancellationToken).ConfigureAwait(false);
        }

        var exe = MpCmdRunCandidates.FirstOrDefault(File.Exists);
        if (exe is null)
        {
            return await ComputeHashSummaryAsync(path, cancellationToken).ConfigureAwait(false);
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = $"-Scan -ScanType 3 -DisableRemediation -File \"{path}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            using var p = Process.Start(psi);
            if (p is null)
            {
                return await ComputeHashSummaryAsync(path, cancellationToken).ConfigureAwait(false);
            }

            var stdoutTask = p.StandardOutput.ReadToEndAsync(cancellationToken);
            var stderrTask = p.StandardError.ReadToEndAsync(cancellationToken);
            await p.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            var stdout = await stdoutTask.ConfigureAwait(false);
            var stderr = await stderrTask.ConfigureAwait(false);
            var combined = string.Join(
                Environment.NewLine,
                new[] { stdout, stderr }.Where(s => !string.IsNullOrWhiteSpace(s)));
            var ok = p.ExitCode == 0;
            return new ScanResult(
                ok,
                string.IsNullOrWhiteSpace(combined) ? $"MpCmdRun завершился с кодом {p.ExitCode}." : combined.Trim(),
                p.ExitCode);
        }
        catch (Exception ex)
        {
            var hash = await ComputeHashSummaryAsync(path, cancellationToken).ConfigureAwait(false);
            return new ScanResult(
                hash.Success,
                hash.Summary + Environment.NewLine + "Defender: " + ex.Message,
                hash.ExitCode);
        }
    }

    private static async Task<ScanResult> ComputeHashSummaryAsync(string path, CancellationToken cancellationToken)
    {
        await using var fs = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 1024 * 1024,
            options: FileOptions.Asynchronous | FileOptions.SequentialScan);

        var hash = await SHA256.HashDataAsync(fs, cancellationToken).ConfigureAwait(false);
        var sb = new StringBuilder(hash.Length * 2);
        foreach (var b in hash)
        {
            sb.Append(b.ToString("x2"));
        }

        return new ScanResult(
            true,
            $"SHA-256: {sb}{Environment.NewLine}{path}",
            0);
    }
}
