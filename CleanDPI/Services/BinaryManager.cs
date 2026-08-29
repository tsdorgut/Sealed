using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Runtime.InteropServices;

namespace CleanDPI.Services;

public class BinaryManager
{
    // Built by .github/workflows/build-goodbyedpi.yml from the vendored
    // external/GoodbyeDPI submodule - not a third-party binary.
    private const string DownloadUrl =
        "https://github.com/tsdorgut/CleanDPI/releases/latest/download/goodbyedpi-engine.zip";

    private static readonly string[] RequiredFiles =
    {
        "goodbyedpi.exe",
        "WinDivert.dll"
    };

    public bool AreBinariesPresent(string enginePath)
    {
        if (string.IsNullOrWhiteSpace(enginePath) || !Directory.Exists(enginePath))
            return false;

        // Check if root enginePath has goodbyedpi.exe and WinDivert.dll
        bool hasRootBinaries = RequiredFiles.All(f => File.Exists(Path.Combine(enginePath, f)));
        if (hasRootBinaries) return true;

        // Check if x86_64 or x86 subfolder has them
        bool has64 = File.Exists(Path.Combine(enginePath, "x86_64", "goodbyedpi.exe"));
        bool has86 = File.Exists(Path.Combine(enginePath, "x86", "goodbyedpi.exe"));

        return has64 || has86;
    }

    public async Task<(bool Success, string Message)> DownloadAndExtractAsync(
        string enginePath, IProgress<(int Percent, string Status)>? progress = null, CancellationToken ct = default)
    {
        var zipPath = Path.Combine(enginePath, "goodbyedpi-turkey.zip");

        try
        {
            Directory.CreateDirectory(enginePath);

            progress?.Report((0, "Downloading GoodbyeDPI-Turkey..."));

            using (var httpClient = new HttpClient())
            {
                httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("CleanDPI/1.0");

                using (var response = await httpClient.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct))
                {
                    response.EnsureSuccessStatusCode();

                    var totalBytes = response.Content.Headers.ContentLength ?? -1;
                    long receivedBytes = 0;

                    await using (var contentStream = await response.Content.ReadAsStreamAsync(ct))
                    await using (var fileStream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
                    {
                        var buffer = new byte[8192];
                        int bytesRead;

                        while ((bytesRead = await contentStream.ReadAsync(buffer, ct)) > 0)
                        {
                            await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
                            receivedBytes += bytesRead;

                            if (totalBytes > 0)
                            {
                                var percent = (int)(receivedBytes * 90 / totalBytes);
                                progress?.Report((percent, $"Downloading... {receivedBytes / 1024}KB / {totalBytes / 1024}KB"));
                            }
                        }
                    }
                }
            }

            progress?.Report((90, "Extracting files..."));

            // Extract ZIP (fileStream is completely closed and disposed above)
            ZipFile.ExtractToDirectory(zipPath, enginePath, overwriteFiles: true);

            // Determine architecture folder (x86_64 for 64-bit Windows, x86 for 32-bit)
            string archFolder = Environment.Is64BitOperatingSystem ? "x86_64" : "x86";
            string archPath = Path.Combine(enginePath, archFolder);

            if (Directory.Exists(archPath))
            {
                // Copy the required binaries (goodbyedpi.exe, WinDivert.dll, WinDivert64.sys/WinDivert32.sys) to engine root
                foreach (var file in Directory.GetFiles(archPath))
                {
                    var destFile = Path.Combine(enginePath, Path.GetFileName(file));
                    File.Copy(file, destFile, overwrite: true);
                }
            }

            // Clean up ZIP
            try
            {
                if (File.Exists(zipPath))
                    File.Delete(zipPath);
            }
            catch { }

            progress?.Report((100, "Ready!"));

            if (!AreBinariesPresent(enginePath))
                return (false, "Extraction completed but binaries were not found.");

            return (true, "GoodbyeDPI-Turkey downloaded and ready to use!");
        }
        catch (OperationCanceledException)
        {
            return (false, "Download cancelled.");
        }
        catch (Exception ex)
        {
            return (false, $"Download failed: {ex.Message}");
        }
        finally
        {
            // Clean up zip if still exists on error
            try
            {
                if (File.Exists(zipPath))
                    File.Delete(zipPath);
            }
            catch { }
        }
    }
}
