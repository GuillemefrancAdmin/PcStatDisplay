using System.IO;
using System.Text.Json;

namespace PcStatDisplay.Services;

/// <summary>
/// Crash ledger for the sensor service, kept in service-state.json next to service.log.
///
/// A Windows service process that is killed, or that dies in native code, never reaches OnStop, so it leaves no
/// "Sensor service stopping" line and nothing in the log says it went wrong. This ledger closes that gap: the run
/// writes "running" when it starts and clears it when it stops cleanly, so the *next* start can report that the
/// previous run ended abruptly and count how many in a row did.
///
/// After <see cref="GpuDisableStreak"/> unclean runs in a row the GPU hardware is skipped. It is the only part of
/// LibreHardwareMonitor that calls a third-party native library (nvml.dll, shipped in System32 by the NVIDIA driver),
/// and a fault there takes the process down in a way no managed catch can survive - see the "Application Error" and
/// ".NET Runtime" records in the Windows Application log.
/// </summary>
public sealed class CrashGuard
{
    /// <summary>Unclean runs in a row tolerated before the GPU path is switched off.</summary>
    public const int GpuDisableStreak = 2;

    /// <summary>
    /// How long a GPU-disabled run must stay up, and shut down cleanly, before the GPU path is tried again. Below this
    /// the latch stays closed, so a machine that crashes in nvml.dll is not retried on every restart.
    /// </summary>
    public static readonly TimeSpan SurviveWindow = TimeSpan.FromMinutes(10);

    readonly string _path;
    readonly Func<DateTime> _clock;

    /// <summary>True while a run is open, so End() without Begin() does nothing.</summary>
    bool _open;
    DateTime _startedAt = DateTime.MinValue;

    public CrashGuard() : this(Path.Combine(Path.GetDirectoryName(Log.FilePath) ?? AppContext.BaseDirectory, "service-state.json"),
                               () => DateTime.UtcNow) { }

    public CrashGuard(string path) : this(path, () => DateTime.UtcNow) { }

    /// <summary>Tests use their own file and their own clock.</summary>
    internal CrashGuard(string path, Func<DateTime> clock)
    {
        _path = path;
        _clock = clock;
    }

    /// <summary>
    /// Reads the ledger, records that a run is starting and answers whether the GPU hardware may be used.
    /// Logs what it found; returns false when the GPU tiles should show "--".
    /// </summary>
    public bool Begin()
    {
        State prev = Read();
        int streak = prev.running ? prev.uncleanStreak + 1 : 0;
        bool gpuDisabled = prev.gpuDisabled || streak >= GpuDisableStreak;

        if (prev.running)
            Log.Warn($"The previous sensor service run (pid {prev.pid}) never logged a stop: it was killed or it " +
                     $"crashed. Unclean runs in a row: {streak}. See the Windows Application log for the fault.");
        if (gpuDisabled && !prev.gpuDisabled)
            Log.Warn($"Skipping the GPU sensors after {streak} service runs in a row that ended without a stop. " +
                     "The GPU tiles show \"--\" until the cause is fixed; set \"gpu.enabled\": true in sensors.json " +
                     "to retry it.");

        _startedAt = _clock();
        _open = true;
        Write(new State(running: true, uncleanStreak: streak, gpuDisabled: gpuDisabled, pid: Environment.ProcessId,
                        startedAt: _startedAt));
        return !gpuDisabled;
    }

    /// <summary>Marks this run as shut down cleanly. Safe to call more than once.</summary>
    public void End()
    {
        if (!_open) return;
        _open = false;

        State prev = Read();
        // A clean run that had the GPU on proves the GPU path is safe again. A run that had it off only re-arms it
        // once it has actually stayed up, so a crash-prone machine is not retried on every restart.
        bool survived = _clock() - _startedAt >= SurviveWindow;
        Write(new State(running: false, uncleanStreak: 0, gpuDisabled: prev.gpuDisabled && !survived, pid: 0,
                        startedAt: _startedAt));
    }

    /// <summary>
    /// Forgets the history: GPU allowed again, streak cleared. Used by --reset-crash-guard once the cause is fixed,
    /// or after a forced kill during an upgrade counted as a crash. A run that is still going keeps its "running"
    /// marker, so resetting never hides a crash that happens after it.
    /// </summary>
    public void Reset()
    {
        var prev = Read();
        _open = false;
        Write(new State(running: prev.running, uncleanStreak: 0, gpuDisabled: false, pid: prev.pid,
                        startedAt: prev.startedAt));
        Log.Info("Sensor service crash ledger reset.");
    }

    /// <summary>What the ledger says right now (used by the tests).</summary>
    internal State Peek() => Read();

    internal record State(bool running, int uncleanStreak, bool gpuDisabled, int pid, DateTime startedAt);

    State Read()
    {
        try
        {
            if (!File.Exists(_path)) return new State(false, 0, false, 0, DateTime.MinValue);
            return JsonSerializer.Deserialize<State>(File.ReadAllText(_path)) ?? new State(false, 0, false, 0, DateTime.MinValue);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new State(false, 0, false, 0, DateTime.MinValue);
        }
    }

    void Write(State state)
    {
        try
        {
            var dir = Path.GetDirectoryName(_path);
            if (dir is not null) Directory.CreateDirectory(dir);
            File.WriteAllText(_path, JsonSerializer.Serialize(state));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("sensor-state.json could not be written", ex);
        }
    }
}
