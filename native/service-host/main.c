/*
 * Sealed.EngineService - minimal Windows Service host for goodbyedpi.dll.
 *
 * Sealed's "Install as Windows Service" feature (Sealed/Services/
 * WindowsServiceManager.cs) needs sc.exe to point binPath at an .exe -
 * a DLL loaded in-process by Sealed.exe can't be that target. This shim is
 * what SCM actually launches; its only job is to register with the SCM,
 * then drive goodbyedpi.dll's exported goodbyedpi_start()/goodbyedpi_stop()
 * from the service control handler.
 *
 * Structurally this mirrors the SCM registration pattern in GoodbyeDPI's
 * own external/GoodbyeDPI/src/service.c (service_register/service_main/
 * service_controlhandler calling main()/deinit_all() directly in-process).
 * It isn't reused as-is because it calls main() by name, a symbol that no
 * longer exists once GoodbyeDPI is built as goodbyedpi.dll - see
 * native/patches/goodbyedpi-0.2.3rc3-sealed-dll.patch, which renames it to
 * goodbyedpi_main() and excludes service.c from the DLL build entirely.
 */
#include <windows.h>
#include <stdio.h>

#define SERVICE_NAME "Sealed.Engine"

typedef void (__cdecl *GdLogCallback)(const char *line);
typedef void (__cdecl *GdStatusCallback)(int isRunning, int lastErrorCode);

__declspec(dllimport) void __cdecl goodbyedpi_set_log_callback(GdLogCallback cb);
__declspec(dllimport) void __cdecl goodbyedpi_set_status_callback(GdStatusCallback cb);
__declspec(dllimport) int  __cdecl goodbyedpi_start(int argc, char **argv);
__declspec(dllimport) void __cdecl goodbyedpi_stop(void);

static SERVICE_STATUS g_status;
static SERVICE_STATUS_HANDLE g_status_handle;
static HANDLE g_stop_event;
static int g_argc = 0;
static char **g_argv = NULL;

/* No console/log viewer is attached to a service process - route to the
 * debugger channel so `DebugView`/an attached debugger can still see it. */
static void __cdecl on_log(const char *line) {
    OutputDebugStringA(line);
}

static void __cdecl on_status(int isRunning, int lastErrorCode) {
    (void)isRunning;
    (void)lastErrorCode;
}

static void report_status(DWORD state, DWORD exitCode) {
    g_status.dwCurrentState = state;
    g_status.dwWin32ExitCode = exitCode;
    g_status.dwCheckPoint = 0;
    SetServiceStatus(g_status_handle, &g_status);
}

static void WINAPI service_controlhandler(DWORD request) {
    switch (request) {
        case SERVICE_CONTROL_STOP:
        case SERVICE_CONTROL_SHUTDOWN:
            report_status(SERVICE_STOP_PENDING, 0);
            /* Blocks until goodbyedpi.dll's worker thread has fully joined -
             * see goodbyedpi_stop() in dllwrap.c. */
            goodbyedpi_stop();
            SetEvent(g_stop_event);
            report_status(SERVICE_STOPPED, 0);
            break;
        default:
            SetServiceStatus(g_status_handle, &g_status);
            break;
    }
}

static void WINAPI service_main(DWORD argc, char **argv) {
    (void)argc;
    (void)argv;

    g_status.dwServiceType = SERVICE_WIN32_OWN_PROCESS;
    g_status.dwControlsAccepted = SERVICE_ACCEPT_STOP | SERVICE_ACCEPT_SHUTDOWN;
    g_status.dwServiceSpecificExitCode = 0;
    g_status.dwWaitHint = 5000;
    report_status(SERVICE_START_PENDING, 0);

    g_status_handle = RegisterServiceCtrlHandler(SERVICE_NAME, service_controlhandler);
    if (!g_status_handle) return;

    g_stop_event = CreateEvent(NULL, TRUE, FALSE, NULL);
    if (!g_stop_event) {
        report_status(SERVICE_STOPPED, ERROR_NOT_ENOUGH_MEMORY);
        return;
    }

    goodbyedpi_set_log_callback(on_log);
    goodbyedpi_set_status_callback(on_status);

    /* g_argc/g_argv are the real command line SCM used to launch this
     * process (captured in main() below, from the same binPath convention
     * WindowsServiceManager.cs already uses for the arguments string) -
     * NOT service_main's own argc/argv, which is a separate SCM mechanism
     * ("sc start <name> <extra-args>") this shim doesn't use. */
    if (goodbyedpi_start(g_argc, g_argv) != 0) {
        report_status(SERVICE_STOPPED, ERROR_SERVICE_SPECIFIC_ERROR);
        return;
    }

    report_status(SERVICE_RUNNING, 0);

    /* goodbyedpi_start() returns immediately - the actual filtering runs on
     * goodbyedpi.dll's own worker thread. Block here until the control
     * handler above has finished handling STOP/SHUTDOWN, then let
     * service_main return so SCM sees the service as fully stopped. */
    WaitForSingleObject(g_stop_event, INFINITE);
}

int main(int argc, char *argv[]) {
    g_argc = argc;
    g_argv = argv;

    SERVICE_TABLE_ENTRY service_table[] = {
        { SERVICE_NAME, (LPSERVICE_MAIN_FUNCTION)service_main },
        { NULL, NULL }
    };

    if (!StartServiceCtrlDispatcher(service_table)) {
        fprintf(stderr,
            "Sealed.EngineService must be started by the Service Control Manager "
            "(error %lu). Install it via Sealed's \"Install as Windows Service\" "
            "option instead of running it directly.\n",
            (unsigned long)GetLastError());
        return 1;
    }

    return 0;
}
