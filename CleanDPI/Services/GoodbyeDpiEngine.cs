using System.Diagnostics;
using System.IO;

namespace CleanDPI.Services;

public class GoodbyeDpiEngine : IDisposable
{
    private Process? _process;
    private readonly object _lock = new();

    public event Action<string>? OnLogOutput;
    public event Action<bool>? OnStatusChanged;

    public bool IsRunning
    {
        get
        {
            lock (_lock)
                return _process != null && !_process.HasExited;
        }
    }

    public void Start(string enginePath, string arguments)
    {
        lock (_lock)
        {
            if (IsRunning) return;

            var exePath = Path.Combine(enginePath, "goodbyedpi.exe");
            var workingDir = enginePath;

            if (!File.Exists(exePath))
            {
                var x64Path = Path.Combine(enginePath, "x86_64", "goodbyedpi.exe");
                var x86Path = Path.Combine(enginePath, "x86", "goodbyedpi.exe");
                if (Environment.Is64BitOperatingSystem && File.Exists(x64Path))
                {
                    exePath = x64Path;
                    workingDir = Path.Combine(enginePath, "x86_64");
                }
                else if (File.Exists(x86Path))
                {
                    exePath = x86Path;
                    workingDir = Path.Combine(enginePath, "x86");
                }
                else if (File.Exists(x64Path))
                {
                    exePath = x64Path;
                    workingDir = Path.Combine(enginePath, "x86_64");
                }
                else
                {
                    throw new FileNotFoundException($"goodbyedpi.exe not found at: {exePath}");
                }
            }

            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = arguments,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };

            proc.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    OnLogOutput?.Invoke(e.Data);
            };

            proc.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                    OnLogOutput?.Invoke($"[ERROR] {e.Data}");
            };

            proc.Exited += (_, _) =>
            {
                lock (_lock)
                {
                    if (_process == proc)
                    {
                        _process = null;
                        OnLogOutput?.Invoke("[CleanDPI] GoodbyeDPI process exited.");
                        OnStatusChanged?.Invoke(false);
                    }
                }
            };

            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            _process = proc;

            OnLogOutput?.Invoke($"[CleanDPI] Started: goodbyedpi.exe {arguments}");
            OnStatusChanged?.Invoke(true);
        }
    }

    public async Task StopAsync()
    {
        Process? procToKill = null;

        lock (_lock)
        {
            if (_process != null)
            {
                procToKill = _process;
                _process = null;
            }
        }

        if (procToKill == null)
        {
            OnStatusChanged?.Invoke(false);
            return;
        }

        await Task.Run(() =>
        {
            try
            {
                if (!procToKill.HasExited)
                {
                    procToKill.Kill(entireProcessTree: true);
                    procToKill.WaitForExit(1500);
                }
            }
            catch { }
            finally
            {
                try { procToKill.Dispose(); } catch { }
            }
        });

        OnLogOutput?.Invoke("[CleanDPI] GoodbyeDPI stopped.");
        OnStatusChanged?.Invoke(false);
    }

    public void Stop()
    {
        // Synchronous wrapper that safely delegates to background thread
        Task.Run(StopAsync).GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        Stop();
    }
}
