using System.IO;

namespace Sealed.Services;

/// <summary>
/// Resolves where Sealed looks for the GoodbyeDPI engine binaries
/// (goodbyedpi.dll, WinDivert.dll/.sys, Sealed.EngineService.exe): first
/// wherever the app itself is currently running from, then the configured
/// download directory as a fallback for when the engine was fetched
/// separately via BinaryManager.
/// </summary>
public static class EnginePathResolver
{
    /// <summary>
    /// Candidate base directories to search, in priority order: the
    /// process's current working directory (how it was launched), the
    /// directory containing Sealed.exe itself (where it's installed), and
    /// finally <paramref name="downloadDir"/>. Each candidate is checked at
    /// its root and in an "x86_64" subfolder (matching the engine release
    /// zip's layout) by <see cref="FindEngineDirectory"/>.
    /// </summary>
    public static IEnumerable<string> CandidateDirectories(string downloadDir)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var dir in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory, downloadDir })
        {
            if (string.IsNullOrWhiteSpace(dir)) continue;

            string full;
            try { full = Path.GetFullPath(dir); }
            catch { continue; }

            if (seen.Add(full))
                yield return full;
        }
    }

    /// <summary>
    /// Finds the first candidate directory (root or "x86_64" subfolder)
    /// that contains every file in <paramref name="requiredFiles"/>.
    /// Returns null if none do.
    /// </summary>
    public static string? FindEngineDirectory(string downloadDir, params string[] requiredFiles)
    {
        foreach (var baseDir in CandidateDirectories(downloadDir))
        {
            if (requiredFiles.All(f => File.Exists(Path.Combine(baseDir, f))))
                return baseDir;

            var x64Dir = Path.Combine(baseDir, "x86_64");
            if (requiredFiles.All(f => File.Exists(Path.Combine(x64Dir, f))))
                return x64Dir;
        }

        return null;
    }
}
