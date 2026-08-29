using System.IO;
using System.Runtime.InteropServices;

namespace Sealed.Services;

public class GoodbyeDpiEngine : IDisposable
{
    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private delegate void GdLogCallback(string line);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GdStatusCallback(int isRunning, int lastErrorCode);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GoodbyeDpiSetLogCallback(GdLogCallback cb);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GoodbyeDpiSetStatusCallback(GdStatusCallback cb);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int GoodbyeDpiStart(int argc, IntPtr argv);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate void GoodbyeDpiStop();

    private const int ErrorAlreadyRunningElsewhere = 11;

    private readonly object _lock = new();

    private IntPtr _dllHandle;
    private GoodbyeDpiStop? _nativeStop;

    // Kept alive as instance fields for as long as the DLL is loaded - a
    // delegate with no surviving managed reference is GC-eligible even
    // while native code still holds the function pointer it was marshaled
    // from, which crashes the process the next time native code calls it.
    private GdLogCallback? _logCallback;
    private GdStatusCallback? _statusCallback;

    private volatile bool _isRunning;

    public event Action<string>? OnLogOutput;
    public event Action<bool>? OnStatusChanged;

    public bool IsRunning => _isRunning;

    public void Start(string enginePath, string arguments)
    {
        lock (_lock)
        {
            if (IsRunning) return;

            // Checks the launch directory and the install directory before
            // falling back to enginePath, the configured download
            // directory - see EnginePathResolver.
            var dllDir = EnginePathResolver.FindEngineDirectory(enginePath, "goodbyedpi.dll")
                ?? throw new FileNotFoundException(
                    $"goodbyedpi.dll not found in the launch directory, install directory, or {enginePath}");
            var dllPath = Path.Combine(dllDir, "goodbyedpi.dll");

            var handle = NativeLibrary.Load(dllPath);

            var setLogCallback = Marshal.GetDelegateForFunctionPointer<GoodbyeDpiSetLogCallback>(
                NativeLibrary.GetExport(handle, "goodbyedpi_set_log_callback"));
            var setStatusCallback = Marshal.GetDelegateForFunctionPointer<GoodbyeDpiSetStatusCallback>(
                NativeLibrary.GetExport(handle, "goodbyedpi_set_status_callback"));
            var start = Marshal.GetDelegateForFunctionPointer<GoodbyeDpiStart>(
                NativeLibrary.GetExport(handle, "goodbyedpi_start"));
            var stop = Marshal.GetDelegateForFunctionPointer<GoodbyeDpiStop>(
                NativeLibrary.GetExport(handle, "goodbyedpi_stop"));

            var logCallback = new GdLogCallback(HandleNativeLog);
            var statusCallback = new GdStatusCallback(HandleNativeStatus);
            setLogCallback(logCallback);
            setStatusCallback(statusCallback);

            _dllHandle = handle;
            _nativeStop = stop;
            _logCallback = logCallback;
            _statusCallback = statusCallback;

            OnLogOutput?.Invoke($"[Sealed] Starting: goodbyedpi.dll {arguments}");

            // A synchronous failure return here (thread creation failed, ...)
            // already reported itself via the status callback - see
            // goodbyedpi_start in dllwrap.c - so the return value itself
            // doesn't need handling here.
            var argv = BuildArgv(arguments);
            try
            {
                start(argv.Argc, argv.Pointer);
            }
            finally
            {
                argv.Dispose();
            }
        }
    }

    public async Task StopAsync()
    {
        IntPtr handleToFree;
        GoodbyeDpiStop? stop;

        lock (_lock)
        {
            handleToFree = _dllHandle;
            stop = _nativeStop;
            _dllHandle = IntPtr.Zero;
            _nativeStop = null;
            _logCallback = null;
            _statusCallback = null;
        }

        if (handleToFree == IntPtr.Zero || stop == null)
        {
            OnStatusChanged?.Invoke(false);
            return;
        }

        await Task.Run(() =>
        {
            try
            {
                // Blocks until the DLL's worker thread has fully joined -
                // its own status callback already fires isRunning=false
                // from that thread before this returns.
                stop();
            }
            catch { }
            finally
            {
                try { NativeLibrary.Free(handleToFree); } catch { }
            }
        });

        OnLogOutput?.Invoke("[Sealed] GoodbyeDPI stopped.");
    }

    public void Stop()
    {
        // Synchronous wrapper that safely delegates to background thread
        Task.Run(StopAsync).GetAwaiter().GetResult();
    }

    private void HandleNativeLog(string line)
    {
        // A single gd_log() call can carry embedded newlines (e.g. the
        // multi-line WinDivert error explanations) - split so each UI log
        // line matches the granularity the old line-by-line stdout reader
        // produced.
        foreach (var part in line.Split('\n'))
        {
            var trimmed = part.TrimEnd('\r');
            if (trimmed.Length > 0)
                OnLogOutput?.Invoke(trimmed);
        }
    }

    private void HandleNativeStatus(int isRunning, int lastErrorCode)
    {
        _isRunning = isRunning != 0;

        if (!_isRunning && lastErrorCode == ErrorAlreadyRunningElsewhere)
            OnLogOutput?.Invoke("[Sealed] GoodbyeDPI is already running as a Windows Service.");
        else if (!_isRunning && lastErrorCode != 0)
            OnLogOutput?.Invoke($"[Sealed] GoodbyeDPI stopped with error code {lastErrorCode}.");

        OnStatusChanged?.Invoke(_isRunning);
    }

    private static NativeArgv BuildArgv(string arguments)
    {
        var tokens = arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return new NativeArgv(tokens);
    }

    /// <summary>
    /// Marshals a managed string array into a native char*[] (argv) for the
    /// duration of one goodbyedpi_start() call. goodbyedpi_start() copies
    /// every entry into thread-owned storage before returning (see
    /// dllwrap.c), so it's safe to free this immediately after the call.
    /// </summary>
    private sealed class NativeArgv : IDisposable
    {
        private readonly IntPtr[] _entries;

        public NativeArgv(IReadOnlyList<string> tokens)
        {
            // argv[0] is conventionally the program name; goodbyedpi's own
            // argument parser (getopt_long) never inspects it.
            Argc = tokens.Count + 1;
            _entries = new IntPtr[Argc];
            _entries[0] = Marshal.StringToHGlobalAnsi("goodbyedpi");
            for (var i = 0; i < tokens.Count; i++)
                _entries[i + 1] = Marshal.StringToHGlobalAnsi(tokens[i]);

            Pointer = Marshal.AllocHGlobal(IntPtr.Size * Argc);
            for (var i = 0; i < Argc; i++)
                Marshal.WriteIntPtr(Pointer, i * IntPtr.Size, _entries[i]);
        }

        public int Argc { get; }
        public IntPtr Pointer { get; }

        public void Dispose()
        {
            foreach (var entry in _entries)
            {
                if (entry != IntPtr.Zero)
                    Marshal.FreeHGlobal(entry);
            }
            if (Pointer != IntPtr.Zero)
                Marshal.FreeHGlobal(Pointer);
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
