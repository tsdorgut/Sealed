using System.Diagnostics;
using System.IO;

namespace Sealed.Services;

public class WindowsServiceManager
{
    private const string ServiceName = "Sealed.Engine";
    private const string ServiceDisplayName = "Sealed Engine";

    public bool IsServiceInstalled()
    {
        try
        {
            var result = RunCommand("sc.exe", $"query {ServiceName}");
            return !result.Contains("1060"); // ERROR_SERVICE_DOES_NOT_EXIST
        }
        catch { return false; }
    }

    public bool IsServiceRunning()
    {
        try
        {
            var result = RunCommand("sc.exe", $"query {ServiceName}");
            return result.Contains("RUNNING");
        }
        catch { return false; }
    }

    public (bool Success, string Message) InstallService(string enginePath, string arguments)
    {
        try
        {
            if (IsServiceInstalled())
                RemoveService();

            // sc.exe can only point binPath at an .exe, not a DLL loaded
            // in-process - Sealed.EngineService.exe is the thin shim that
            // loads goodbyedpi.dll and drives it via SCM (see
            // native/service-host in the repo). Sealed itself uses
            // GoodbyeDpiEngine's in-process goodbyedpi.dll directly.
            // Checks the launch directory and the install directory before
            // falling back to enginePath, the configured download
            // directory - see EnginePathResolver.
            var exeDir = EnginePathResolver.FindEngineDirectory(enginePath, "Sealed.EngineService.exe") ?? enginePath;
            var exePath = Path.Combine(exeDir, "Sealed.EngineService.exe");
            var binPath = $"\"{exePath}\" {arguments}";

            var result = RunCommand("sc.exe",
                $"create {ServiceName} binPath= \"{binPath}\" DisplayName= \"{ServiceDisplayName}\" start= auto");

            if (result.Contains("SUCCESS") || result.Contains("BAŞARILI"))
            {
                // Start the service
                RunCommand("sc.exe", $"start {ServiceName}");
                return (true, "Service installed and started successfully.");
            }

            return (false, $"Failed to install service: {result}");
        }
        catch (Exception ex)
        {
            return (false, $"Error installing service: {ex.Message}");
        }
    }

    public (bool Success, string Message) RemoveService()
    {
        try
        {
            RunCommand("sc.exe", $"stop {ServiceName}");
            System.Threading.Thread.Sleep(1000);
            var result = RunCommand("sc.exe", $"delete {ServiceName}");

            if (result.Contains("SUCCESS") || result.Contains("BAŞARILI"))
                return (true, "Service removed successfully.");

            return (false, $"Failed to remove service: {result}");
        }
        catch (Exception ex)
        {
            return (false, $"Error removing service: {ex.Message}");
        }
    }

    public (bool Success, string Message) StartService()
    {
        try
        {
            var result = RunCommand("sc.exe", $"start {ServiceName}");
            return (true, "Service started.");
        }
        catch (Exception ex)
        {
            return (false, $"Error starting service: {ex.Message}");
        }
    }

    public (bool Success, string Message) StopService()
    {
        try
        {
            var result = RunCommand("sc.exe", $"stop {ServiceName}");
            return (true, "Service stopped.");
        }
        catch (Exception ex)
        {
            return (false, $"Error stopping service: {ex.Message}");
        }
    }

    private string RunCommand(string fileName, string arguments)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        var error = proc.StandardError.ReadToEnd();
        proc.WaitForExit(10000);
        return output + error;
    }
}
