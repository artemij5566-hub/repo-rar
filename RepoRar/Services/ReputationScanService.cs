using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace RepoRar.Services;

/// <summary>
/// Облачная проверка: SHA-256 + VirusTotal v3 (если задан ключ <c>REPORAR_VT_API_KEY</c>).
/// Без ключа возвращается хеш и инструкция — без «пустых» обещаний.
/// </summary>
public sealed class ReputationScanService : IReputationScanService
{
    private const string ApiKeyEnv = "REPORAR_VT_API_KEY";
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(45),
    };

    public async Task<ReputationLookupResult> LookupFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
        {
            return new ReputationLookupResult(false, "Файл не найден.", null);
        }

        await using var fs = new FileStream(
            filePath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite | FileShare.Delete,
            bufferSize: 1024 * 1024,
            options: FileOptions.Asynchronous | FileOptions.SequentialScan);

        var hash = await SHA256.HashDataAsync(fs, cancellationToken).ConfigureAwait(false);
        var hex = Convert.ToHexString(hash).ToLowerInvariant();

        var apiKey = Environment.GetEnvironmentVariable(ApiKeyEnv, EnvironmentVariableTarget.User)
                     ?? Environment.GetEnvironmentVariable(ApiKeyEnv, EnvironmentVariableTarget.Process);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new ReputationLookupResult(
                true,
                $"SHA-256: {hex}{Environment.NewLine}{Environment.NewLine}" +
                "Облако: ключ VirusTotal не задан. Задайте переменную окружения REPORAR_VT_API_KEY (https://www.virustotal.com/gui/my-apikey), " +
                "после этого повторите проверку — будет запрос к базе VT по хешу.",
                hex);
        }

        try
        {
            using var req = new HttpRequestMessage(
                HttpMethod.Get,
                $"https://www.virustotal.com/api/v3/files/{hex}");
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            req.Headers.Add("x-apikey", apiKey.Trim());

            using var resp = await Http.SendAsync(req, cancellationToken).ConfigureAwait(false);
            var body = await resp.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return new ReputationLookupResult(
                    true,
                    $"SHA-256: {hex}{Environment.NewLine}{Environment.NewLine}" +
                    "VirusTotal: этот файл ещё ни разу не загружали в базу (404). Локально файл не помечен как «известно вредный» по VT.",
                    hex);
            }

            if (!resp.IsSuccessStatusCode)
            {
                return new ReputationLookupResult(
                    false,
                    $"SHA-256: {hex}{Environment.NewLine}VirusTotal HTTP {(int)resp.StatusCode}: {Truncate(body, 400)}",
                    hex);
            }

            var summary = ParseVtSummary(body);
            return new ReputationLookupResult(true, $"SHA-256: {hex}{Environment.NewLine}{Environment.NewLine}{summary}", hex);
        }
        catch (Exception ex)
        {
            return new ReputationLookupResult(false, $"SHA-256: {hex}{Environment.NewLine}Ошибка запроса: {ex.Message}", hex);
        }
    }

    private static string ParseVtSummary(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data)
                || !data.TryGetProperty("attributes", out var attr)
                || !attr.TryGetProperty("last_analysis_stats", out var stats))
            {
                return "VirusTotal: ответ без статистики движков.";
            }

            var sb = new StringBuilder("VirusTotal (движки): ");
            foreach (var p in stats.EnumerateObject())
            {
                sb.Append(p.Name).Append('=').Append(p.Value.GetInt32()).Append("; ");
            }

            var malicious = stats.TryGetProperty("malicious", out var m) ? m.GetInt32() : 0;
            var suspicious = stats.TryGetProperty("suspicious", out var s) ? s.GetInt32() : 0;
            var harmless = stats.TryGetProperty("harmless", out var h) ? h.GetInt32() : 0;
            if (malicious == 0 && suspicious == 0)
            {
                sb.AppendLine().Append("Итог: по данным VT вредоносных срабатываний нет (можно считать «чисто» по отчёту VT).");
            }
            else
            {
                sb.AppendLine().Append($"Внимание: malicious={malicious}, suspicious={suspicious}.");
            }

            return sb.ToString().Trim();
        }
        catch
        {
            return "VirusTotal: не удалось разобрать JSON-ответ.";
        }
    }

    private static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s) || s.Length <= max)
        {
            return s;
        }

        return s.Substring(0, max) + "…";
    }
}
