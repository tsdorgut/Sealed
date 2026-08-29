using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace Sealed.Services;

public sealed record UpdateCheckResult(
    bool Success,
    bool IsUpdateAvailable,
    string LatestVersion,
    string DownloadUrl,
    string ReleaseNotes,
    string Message);

public class UpdateChecker
{
    // Same repo BinaryManager already downloads the engine release from.
    private const string ReleasesApiUrl = "https://api.github.com/repos/tsdorgut/Sealed/releases/latest";
    private const string InstallerAssetPrefix = "SealedSetup-";

    public async Task<UpdateCheckResult> CheckForUpdateAsync(CancellationToken ct = default)
    {
        try
        {
            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Sealed/1.0");
            httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

            using var response = await httpClient.GetAsync(ReleasesApiUrl, ct);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var tagName = root.TryGetProperty("tag_name", out var tagEl) ? tagEl.GetString() ?? "" : "";
            var notes = root.TryGetProperty("body", out var bodyEl) ? bodyEl.GetString() ?? "" : "";

            string? downloadUrl = null;
            if (root.TryGetProperty("assets", out var assets))
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    var name = asset.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? "" : "";
                    if (name.StartsWith(InstallerAssetPrefix, StringComparison.OrdinalIgnoreCase) &&
                        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.GetProperty("browser_download_url").GetString();
                        break;
                    }
                }
            }

            if (string.IsNullOrEmpty(downloadUrl))
                return new UpdateCheckResult(true, false, tagName, "", notes, "No installer found in the latest release.");

            var latestVersion = ParseVersion(tagName);
            var currentVersion = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0, 0);
            var isNewer = latestVersion != null && latestVersion > currentVersion;

            return new UpdateCheckResult(true, isNewer, tagName, downloadUrl, notes,
                isNewer ? "Update available." : "Up to date.");
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(false, false, "", "", "", $"Update check failed: {ex.Message}");
        }
    }

    public async Task<(bool Success, string PathOrMessage)> DownloadInstallerAsync(
        string url, IProgress<(int Percent, string Status)>? progress = null, CancellationToken ct = default)
    {
        var fileName = Path.GetFileName(new Uri(url).LocalPath);
        var destPath = Path.Combine(Path.GetTempPath(), fileName);

        try
        {
            progress?.Report((0, "Downloading update..."));

            using var httpClient = new HttpClient();
            httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Sealed/1.0");

            using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();

            var totalBytes = response.Content.Headers.ContentLength ?? -1;
            long receivedBytes = 0;

            await using (var contentStream = await response.Content.ReadAsStreamAsync(ct))
            await using (var fileStream = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
            {
                var buffer = new byte[8192];
                int bytesRead;

                while ((bytesRead = await contentStream.ReadAsync(buffer, ct)) > 0)
                {
                    await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                    receivedBytes += bytesRead;

                    if (totalBytes > 0)
                    {
                        var percent = (int)(receivedBytes * 100 / totalBytes);
                        progress?.Report((percent, $"Downloading update... {receivedBytes / 1024}KB / {totalBytes / 1024}KB"));
                    }
                }
            }

            return (true, destPath);
        }
        catch (OperationCanceledException)
        {
            return (false, "Download cancelled.");
        }
        catch (Exception ex)
        {
            return (false, $"Download failed: {ex.Message}");
        }
    }

    // Launched with UseShellExecute so the installer gets its own elevation
    // prompt - Sealed itself is about to exit and can't stay elevated for it.
    public static void LaunchInstaller(string installerPath)
    {
        Process.Start(new ProcessStartInfo(installerPath) { UseShellExecute = true });
    }

    private static Version? ParseVersion(string tag)
    {
        var trimmed = tag.TrimStart('v', 'V');
        return Version.TryParse(trimmed, out var v) ? v : null;
    }
}
