using System.Collections.Concurrent;
using System.IO;
using System.IO.Pipes;
using PcStatDisplay.Models;
using PcStatDisplay.Protocol;
using PcStatDisplay.Services;

namespace PcStatDisplay.Tests;

public sealed class SensorPipeClientTests : IDisposable
{
    readonly string _name = "PcStatDisplay.Test." + Guid.NewGuid().ToString("N");
    readonly BlockingCollection<FeedStatus> _statuses = [];
    readonly BlockingCollection<PanelSnapshot> _snapshots = [];
    readonly SensorPipeClient _client;

    public SensorPipeClientTests()
    {
        _client = new SensorPipeClient(_name, verifyServer: false);
        _client.StatusChanged += _statuses.Add;
        _client.SnapshotReceived += _snapshots.Add;
    }

    public void Dispose() => _client.Dispose();

    /// <summary>Stand-in for the service: accepts one client and writes an envelope every 100 ms until stopped.</summary>
    sealed class FakeServer : IDisposable
    {
        readonly CancellationTokenSource _cts = new();
        readonly Task _task;

        public FakeServer(string name, int version = SensorProtocol.Version)
        {
            _task = Task.Run(async () =>
            {
                using var server = new NamedPipeServerStream(name, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(_cts.Token);
                using var writer = new StreamWriter(server) { AutoFlush = true };
                for (long seq = 1; !_cts.IsCancellationRequested; seq++)
                {
                    string line = SensorProtocol.Serialize(new SnapshotEnvelope(SensorProtocol.Version, seq, DateTimeOffset.UtcNow,
                        new PanelSnapshot { CpuLoad = seq }));
                    if (version != SensorProtocol.Version) line = line.Replace($"\"v\":{SensorProtocol.Version}", $"\"v\":{version}");
                    await writer.WriteLineAsync(line);
                    await Task.Delay(100, _cts.Token);
                }
            });
        }

        public void Dispose()
        {
            _cts.Cancel();
            try { _task.Wait(TimeSpan.FromSeconds(3)); } catch (AggregateException) { }
        }
    }

    static T Take<T>(BlockingCollection<T> items, int seconds = 6)
    {
        Assert.True(items.TryTake(out var item, TimeSpan.FromSeconds(seconds)), $"no {typeof(T).Name} within {seconds} s");
        return item!;
    }

    [Fact]
    public void Connects_and_receives_snapshots()
    {
        using var server = new FakeServer(_name);
        _client.Start();
        Assert.Equal(FeedStatus.Connected, Take(_statuses));
        Assert.NotNull(Take(_snapshots).CpuLoad);
    }

    /// <summary>
    /// Not installed (development): any local server is accepted as a console-mode service. Installed: this test's
    /// in-process server is not the service's process, so it must be rejected.
    /// </summary>
    [Fact]
    public void Verifying_client_accepts_any_server_only_while_the_service_is_not_installed()
    {
        bool installed = System.ServiceProcess.ServiceController.GetServices().Any(s => s.ServiceName == SensorProtocol.ServiceName);
        using var verifying = new SensorPipeClient(_name, verifyServer: true);
        var statuses = new BlockingCollection<FeedStatus>();
        verifying.StatusChanged += statuses.Add;
        using var server = new FakeServer(_name);
        verifying.Start();
        Assert.Equal(installed ? FeedStatus.NotRunning : FeedStatus.Connected, Take(statuses));
    }

    [Fact]
    public void No_service_reports_not_running()
    {
        _client.Start();
        Assert.Equal(FeedStatus.NotRunning, Take(_statuses));
    }

    [Fact]
    public void Server_stop_then_restart_reconnects()
    {
        var server = new FakeServer(_name);
        _client.Start();
        Assert.Equal(FeedStatus.Connected, Take(_statuses));

        server.Dispose();
        Assert.Equal(FeedStatus.NotRunning, Take(_statuses));

        using var again = new FakeServer(_name);
        Assert.Equal(FeedStatus.Connected, Take(_statuses));
        while (_snapshots.TryTake(out _)) { }
        Assert.NotNull(Take(_snapshots).CpuLoad);
    }

    [Fact]
    public void Other_protocol_version_reports_mismatch_and_no_snapshot()
    {
        using var server = new FakeServer(_name, version: SensorProtocol.Version + 1);
        _client.Start();
        Assert.Equal(FeedStatus.VersionMismatch, Take(_statuses));
        Assert.Empty(_snapshots);
    }
}

public class SensorFeedTests
{
    static readonly DateTime T0 = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Fresh_snapshot_is_live_without_notice()
    {
        var feed = new SensorFeed();
        feed.OnStatus(FeedStatus.Connected);
        feed.OnSnapshot(T0);
        Assert.True(feed.IsLive(T0.AddSeconds(1)));
        Assert.Null(feed.Notice(T0.AddSeconds(1)));
    }

    [Fact]
    public void Silence_over_three_seconds_goes_stale()
    {
        var feed = new SensorFeed();
        feed.OnStatus(FeedStatus.Connected);
        feed.OnSnapshot(T0);
        Assert.True(feed.IsLive(T0.AddSeconds(3)));
        Assert.False(feed.IsLive(T0.AddSeconds(3.5)));
        Assert.Equal(SensorFeed.StaleNotice, feed.Notice(T0.AddSeconds(3.5)));
    }

    [Theory]
    [InlineData(FeedStatus.NotRunning, SensorFeed.NotRunningNotice)]
    [InlineData(FeedStatus.VersionMismatch, SensorFeed.VersionNotice)]
    public void Disconnected_states_are_not_live(FeedStatus status, string notice)
    {
        var feed = new SensorFeed();
        feed.OnStatus(FeedStatus.Connected);
        feed.OnSnapshot(T0);
        feed.OnStatus(status);
        Assert.False(feed.IsLive(T0));
        Assert.Equal(notice, feed.Notice(T0));
    }
}

public class FeedStateViewModelTests
{
    [Fact]
    public void Stale_feed_clears_tiles_and_sets_notice_then_fresh_snapshot_clears_notice()
    {
        var vm = new PcStatDisplay.ViewModels.MainViewModel(live: true);
        var feed = new SensorFeed();
        var t0 = DateTime.UtcNow;

        feed.OnStatus(FeedStatus.Connected);
        feed.OnSnapshot(t0);
        vm.ApplySnapshot(new PanelSnapshot { CpuLoad = 42 }, new Peaks(CpuLoad: 42));
        vm.ApplyFeedState(feed.IsLive(t0), feed.Notice(t0));
        Assert.Equal(42, vm.Snapshot.CpuLoad);
        Assert.Null(vm.Notice);

        var later = t0.AddSeconds(4);   // nothing for 4 s
        vm.ApplyFeedState(feed.IsLive(later), feed.Notice(later));
        Assert.Null(vm.Snapshot.CpuLoad);
        Assert.Null(vm.Snapshot.Gpu1.Temp);
        Assert.Equal(SensorFeed.StaleNotice, vm.Notice);
        Assert.Equal(42, vm.Peaks.CpuLoad);   // peaks are kept

        feed.OnSnapshot(later);
        vm.ApplySnapshot(new PanelSnapshot { CpuLoad = 7 }, vm.Peaks);
        vm.ApplyFeedState(feed.IsLive(later), feed.Notice(later));
        Assert.Equal(7, vm.Snapshot.CpuLoad);
        Assert.Null(vm.Notice);
    }
}
