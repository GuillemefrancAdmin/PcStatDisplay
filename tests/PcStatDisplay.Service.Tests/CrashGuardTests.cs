using System.IO;
using PcStatDisplay.Hosting;
using PcStatDisplay.Services;

namespace PcStatDisplay.Service.Tests;

[Collection("Log")]
public class CrashGuardTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("pcstat-guard-").FullName;
    readonly string _state;
    DateTime _now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public CrashGuardTests() => _state = Path.Combine(_dir, "service-state.json");

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    /// <summary>A fresh reader of the same ledger, with the test clock. Each call is one service run.</summary>
    CrashGuard Guard() => new(_state, () => _now);

    [Fact]
    public void A_first_run_allows_the_gpu_and_marks_itself_running()
    {
        var run = Guard();
        Assert.True(run.Begin());
        Assert.True(run.Peek().running);
        Assert.Equal(Environment.ProcessId, run.Peek().pid);
    }

    [Fact]
    public void A_run_that_never_stops_is_reported_by_the_next_one()
    {
        Guard().Begin();                       // this run dies without End(): killed, or crashed in native code
        var run = Guard();
        Assert.True(run.Begin());              // one unclean run is still tolerated
        Assert.Equal(1, run.Peek().uncleanStreak);
        Assert.Contains(Log.Recent, l => l.Contains("[WARN]") && l.Contains("never logged a stop"));
    }

    [Fact]
    public void Two_unclean_runs_switch_the_gpu_off()
    {
        Guard().Begin();
        Assert.True(Guard().Begin());          // streak 1: still on

        var run = Guard();
        Assert.False(run.Begin());             // streak 2: the GPU path is no longer worth the risk
        Assert.True(run.Peek().gpuDisabled);
        Assert.Contains(Log.Recent, l => l.Contains("[WARN]") && l.Contains("Skipping the GPU sensors"));
    }

    [Fact]
    public void A_clean_run_resets_the_streak()
    {
        var run = Guard();
        Assert.True(run.Begin());
        run.End();
        Assert.False(Guard().Peek().running);
        Assert.Equal(0, Guard().Peek().uncleanStreak);
        Assert.True(Guard().Begin());
    }

    [Fact]
    public void The_latch_stays_closed_after_a_short_clean_run()
    {
        Guard().Begin();
        Guard().Begin();
        var run = Guard();
        Assert.False(run.Begin());
        run.End();                                   // clean, but seconds later: proves nothing about the crash

        Assert.False(Guard().Begin());               // not retried on every restart
    }

    [Fact]
    public void A_clean_run_that_stayed_up_rearms_the_gpu()
    {
        Guard().Begin();
        Guard().Begin();
        var run = Guard();
        Assert.False(run.Begin());
        _now += CrashGuard.SurviveWindow + TimeSpan.FromMinutes(1);
        run.End();

        Assert.True(Guard().Begin());
    }

    [Fact]
    public void Reset_clears_the_ledger()
    {
        Guard().Begin();
        Guard().Begin();
        Assert.False(Guard().Begin());

        Guard().Reset();
        Assert.True(Guard().Begin());
    }

    [Fact]
    public void Reset_keeps_a_run_that_is_still_going_marked_running()
    {
        Guard().Begin();                       // a run that is still going
        Guard().Reset();                       // the operator clears the latch while it runs

        Assert.True(Guard().Peek().running);   // so a crash after the reset is still counted
        Assert.False(Guard().Peek().gpuDisabled);
    }

    [Fact]
    public void A_broken_or_missing_state_file_is_ignored()
    {
        File.WriteAllText(_state, "{ not json at all");
        var run = Guard();
        Assert.True(run.Begin());
        Assert.Equal(0, run.Peek().uncleanStreak);   // an unreadable file is treated as no history at all
    }

    [Fact]
    public void The_GPU_is_only_asked_for_when_both_switches_allow_it()
    {
        Assert.True(new SensorService(SensorMap.Empty).GpuHardwareEnabled);
        Assert.False(new SensorService(SensorMap.Empty, gpuAllowed: false).GpuHardwareEnabled);

        var off = SensorMap.Load(Write("""{ "gpu.enabled": false }"""));
        Assert.False(off.GpuEnabled);
        Assert.False(new SensorService(off).GpuHardwareEnabled);
    }

    string Write(string content)
    {
        string path = Path.Combine(_dir, SensorMap.FileName);
        File.WriteAllText(path, content);
        return path;
    }
}

public class SingleInstanceGuardTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("pcstat-lock-").FullName;
    readonly string _lock;

    public SingleInstanceGuardTests() => _lock = Path.Combine(_dir, "service.lock");

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void A_second_holder_leaves_until_the_first_releases()
    {
        var first = new SingleInstanceGuard(_lock);
        Assert.True(first.TryAcquire());

        // The file is open with FileShare.None, so a second holder cannot even open it.
        Assert.False(new SingleInstanceGuard(_lock).TryAcquire());

        first.Release();
        var second = new SingleInstanceGuard(_lock);
        Assert.True(second.TryAcquire());
        second.Release();
    }

    [Fact]
    public void Releasing_twice_and_releasing_never_held_are_harmless()
    {
        var guard = new SingleInstanceGuard(_lock);
        guard.Release();
        Assert.True(guard.TryAcquire());
        guard.Release();
        guard.Release();
    }

    [Fact]
    public void A_lock_path_that_cannot_be_written_still_starts_the_service()
    {
        // Only another holder makes TryAcquire refuse. A missing folder is our own problem, reported and ignored.
        var guard = new SingleInstanceGuard(Path.Combine(_dir, "gone", "service.lock"));
        Assert.True(guard.TryAcquire());
        guard.Release();
    }

    [Fact]
    public void The_lock_file_names_the_last_holder()
    {
        var guard = new SingleInstanceGuard(_lock);
        Assert.True(guard.TryAcquire());
        guard.Release();
        // Readable only once the holder is gone: enough to answer "which process was holding it" after the fact.
        Assert.Equal($"pid {Environment.ProcessId}", File.ReadAllText(_lock));
    }
}
