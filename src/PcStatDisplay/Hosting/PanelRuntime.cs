using System.Windows.Threading;
using PcStatDisplay.Services;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay.Hosting;

/// <summary>
/// Connects the background sources to the view model: snapshots from the sensor service (one UI-thread marshal per
/// snapshot, with its peaks), LM Studio state as it changes, and a second-aligned clock timer that also re-checks the
/// sensor feed, so tiles fall back to "--" with a notice when the service stops or goes quiet.
/// </summary>
public sealed class PanelRuntime : IDisposable
{
    readonly MainViewModel _vm;
    readonly Dispatcher _dispatcher;
    readonly LmStudioClient _lmStudio = new();
    readonly SensorPipeClient _sensors = new();
    readonly SensorFeed _feed = new();
    readonly PeakTracker _peaks = new();
    readonly DispatcherTimer _clock;

    public PanelRuntime(MainViewModel vm, Dispatcher dispatcher)
    {
        _vm = vm;
        _dispatcher = dispatcher;

        _sensors.SnapshotReceived += snapshot =>
        {
            var peaks = _peaks.Update(snapshot);   // pipe-reader thread only
            _dispatcher.InvokeAsync(() =>
            {
                _feed.OnSnapshot(DateTime.UtcNow);
                _vm.ApplySnapshot(snapshot, peaks);
                ApplyFeed();
            }, DispatcherPriority.Render);
        };
        _sensors.StatusChanged += status => _dispatcher.InvokeAsync(() =>
        {
            _feed.OnStatus(status);
            ApplyFeed();
        });
        _lmStudio.StateChanged += state => _dispatcher.InvokeAsync(() => _vm.ApplyModel(state));

        _clock = new DispatcherTimer(DispatcherPriority.Render, dispatcher);
        _clock.Tick += (_, _) => Tick();
    }

    public void Start()
    {
        ApplyFeed();
        Tick();
        _clock.Start();
        _sensors.Start();
        _lmStudio.Start();
    }

    void Tick()
    {
        var now = DateTime.Now;
        _vm.ApplyClock(now, TimeSpan.FromMilliseconds(Environment.TickCount64));
        ApplyFeed();
        // Re-aim at the next whole second (+10 ms) so the display never skips or repeats a second.
        _clock.Interval = TimeSpan.FromMilliseconds(1010 - now.Millisecond);
    }

    void ApplyFeed()
    {
        var now = DateTime.UtcNow;
        _vm.ApplyFeedState(_feed.IsLive(now), _feed.Notice(now));
    }

    public void Dispose()
    {
        _sensors.Dispose();
        _clock.Stop();
        _lmStudio.Dispose();
    }
}
