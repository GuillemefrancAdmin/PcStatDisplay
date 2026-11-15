using System.ComponentModel;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using PcStatDisplay.Models;
using PcStatDisplay.Protocol;

namespace PcStatDisplay.Services;

public enum FeedStatus { NotRunning, Connected, VersionMismatch }

/// <summary>
/// Reads sensor snapshots from the PcStatDisplaySensors service over \\.\pipe\PcStatDisplay.Sensors on a background
/// task: connects (2 s timeout), retries every 2 s while the service is away, and checks that the pipe server really is
/// the service (another process could have created a pipe with that name first). Events fire on the background task.
/// </summary>
public sealed partial class SensorPipeClient : IDisposable
{
    public static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    readonly string _pipeName;
    readonly bool _verifyServer;
    readonly CancellationTokenSource _cts = new();
    FeedStatus? _status;
    Task? _loop;

    public SensorPipeClient() : this(SensorProtocol.PipeName, verifyServer: true) { }

    /// <param name="verifyServer">Tests run their own in-process server, which isn't the Windows service.</param>
    public SensorPipeClient(string pipeName, bool verifyServer)
    {
        _pipeName = pipeName;
        _verifyServer = verifyServer;
    }

    public event Action<PanelSnapshot>? SnapshotReceived;

    /// <summary>Raised when the connection state changes (not on every retry).</summary>
    public event Action<FeedStatus>? StatusChanged;

    public void Start() => _loop ??= Task.Run(() => RunAsync(_cts.Token));

    async Task RunAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            FeedStatus outcome = FeedStatus.NotRunning;
            try
            {
                outcome = await ReadUntilDisconnectedAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException or OperationCanceledException) { }
            catch (Exception ex)
            {
                Log.Error("Sensor pipe client", ex);
            }
            SetStatus(outcome);
            try { await Task.Delay(RetryDelay, ct).ConfigureAwait(false); }
            catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>One connection: returns why it ended.</summary>
    async Task<FeedStatus> ReadUntilDisconnectedAsync(CancellationToken ct)
    {
        using var pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.In, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(ConnectTimeout, ct).ConfigureAwait(false);

        if (_verifyServer && !IsServiceProcess(pipe))
        {
            Log.Warn($"\\\\.\\pipe\\{_pipeName} is not served by the {SensorProtocol.ServiceName} service; ignoring it.");
            return FeedStatus.NotRunning;
        }

        using var reader = new StreamReader(pipe);
        bool loggedInvalid = false;
        while (await reader.ReadLineAsync(ct).ConfigureAwait(false) is { } line)
        {
            switch (SensorProtocol.Parse(line))
            {
                case EnvelopeResult.Ok ok:
                    SetStatus(FeedStatus.Connected);
                    SnapshotReceived?.Invoke(ok.Envelope.Snapshot);
                    break;
                case EnvelopeResult.VersionMismatch m:
                    Log.Warn($"Sensor service speaks protocol v{m.Version}; this panel needs v{SensorProtocol.Version}. Reinstall both together.");
                    return FeedStatus.VersionMismatch;
                case EnvelopeResult.Invalid bad when !loggedInvalid:
                    loggedInvalid = true;
                    Log.Warn($"Unreadable message from the sensor service: {bad.Error}");
                    break;
            }
        }
        return FeedStatus.NotRunning;   // server closed the pipe (service stopping)
    }

    void SetStatus(FeedStatus status)
    {
        if (_status == status) return;
        _status = status;
        Log.Info($"Sensor service: {status}");
        StatusChanged?.Invoke(status);
    }

    // --- server identity: the pipe server's PID must be the PcStatDisplaySensors service's PID ---

    /// <summary>
    /// With the service installed, only its own process may serve the pipe. Without it (development: the service exe
    /// run from a console) any local server is accepted, since there is nothing to impersonate.
    /// </summary>
    static bool IsServiceProcess(NamedPipeClientStream pipe)
    {
        if (!GetNamedPipeServerProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out uint serverPid)) return false;
        uint? servicePid = ServiceProcessId(SensorProtocol.ServiceName, out bool installed);
        if (installed) return servicePid == serverPid;
        if (!_loggedConsoleMode)
        {
            _loggedConsoleMode = true;
            Log.Info($"{SensorProtocol.ServiceName} is not installed; accepting the pipe server (PID {serverPid}) as a console-mode service.");
        }
        return true;
    }

    static bool _loggedConsoleMode;

    /// <summary>PID of the running service, or null (stopped, not installed, or not queryable).</summary>
    static uint? ServiceProcessId(string serviceName, out bool installed)
    {
        installed = true;
        nint scm = OpenSCManagerW(null, null, SC_MANAGER_CONNECT);
        if (scm == 0) return null;
        try
        {
            nint svc = OpenServiceW(scm, serviceName, SERVICE_QUERY_STATUS);
            if (svc == 0)
            {
                installed = Marshal.GetLastPInvokeError() != ERROR_SERVICE_DOES_NOT_EXIST;
                return null;
            }
            try
            {
                var buffer = new byte[Marshal.SizeOf<SERVICE_STATUS_PROCESS>()];
                if (!QueryServiceStatusEx(svc, SC_STATUS_PROCESS_INFO, buffer, buffer.Length, out _))
                    throw new Win32Exception();
                var status = MemoryMarshal.Read<SERVICE_STATUS_PROCESS>(buffer);
                return status.dwCurrentState == SERVICE_RUNNING ? status.dwProcessId : null;
            }
            finally { CloseServiceHandle(svc); }
        }
        catch (Win32Exception) { return null; }
        finally { CloseServiceHandle(scm); }
    }

    const uint SC_MANAGER_CONNECT = 0x1, SERVICE_QUERY_STATUS = 0x4, SERVICE_RUNNING = 4;
    const int ERROR_SERVICE_DOES_NOT_EXIST = 1060;
    const int SC_STATUS_PROCESS_INFO = 0;

    [StructLayout(LayoutKind.Sequential)]
    struct SERVICE_STATUS_PROCESS
    {
        public uint dwServiceType, dwCurrentState, dwControlsAccepted, dwWin32ExitCode, dwServiceSpecificExitCode,
                    dwCheckPoint, dwWaitHint, dwProcessId, dwServiceFlags;
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeServerProcessId(nint pipe, out uint serverProcessId);

    [LibraryImport("advapi32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint OpenSCManagerW(string? machineName, string? databaseName, uint access);

    [LibraryImport("advapi32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint OpenServiceW(nint scm, string serviceName, uint access);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryServiceStatusEx(nint service, int infoLevel, [Out] byte[] buffer, int bufferSize, out int bytesNeeded);

    [LibraryImport("advapi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseServiceHandle(nint handle);

    public void Dispose()
    {
        _cts.Cancel();
        try { _loop?.Wait(TimeSpan.FromSeconds(3)); }
        catch (AggregateException) { }
    }
}

/// <summary>
/// Decides what the panel shows from the connection status and the time of the last snapshot: live values, or "--"
/// with a notice when the service is missing, silent for more than <see cref="StaleAfter"/>, or a different version.
/// UI thread only.
/// </summary>
public sealed class SensorFeed
{
    public static readonly TimeSpan StaleAfter = TimeSpan.FromSeconds(3);

    public const string NotRunningNotice = "Sensor service not running";
    public const string StaleNotice = "Sensor service not responding";
    public const string VersionNotice = "Panel and sensor service versions don't match";

    FeedStatus _status = FeedStatus.NotRunning;
    DateTime? _lastSnapshotUtc;

    public void OnStatus(FeedStatus status) => _status = status;

    public void OnSnapshot(DateTime utcNow) => _lastSnapshotUtc = utcNow;

    public bool IsLive(DateTime utcNow) =>
        _status == FeedStatus.Connected && _lastSnapshotUtc is { } t && utcNow - t <= StaleAfter;

    public string? Notice(DateTime utcNow) => _status switch
    {
        FeedStatus.VersionMismatch => VersionNotice,
        FeedStatus.NotRunning => NotRunningNotice,
        _ when !IsLive(utcNow) => StaleNotice,
        _ => null,
    };
}
