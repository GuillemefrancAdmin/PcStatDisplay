using System.Windows.Threading;

namespace PcStatDisplay.Hosting;

/// <summary>
/// "Identify monitors": shows an <see cref="IdentifyOverlay"/> on every connected monitor, numbered as in "Move to
/// monitor", for <see cref="IdentifyDuration"/>. Showing again while they are up replaces them and restarts the time.
/// </summary>
sealed class MonitorIdentifier
{
    public static readonly TimeSpan IdentifyDuration = TimeSpan.FromSeconds(10);

    readonly List<IdentifyOverlay> _overlays = [];
    readonly DispatcherTimer _timer = new();

    /// <param name="duration">How long the labels stay; <see cref="IdentifyDuration"/> unless a test shortens it.</param>
    public MonitorIdentifier(TimeSpan? duration = null)
    {
        _timer.Interval = duration ?? IdentifyDuration;
        _timer.Tick += (_, _) => Close();
    }

    /// <summary>Number of labels on screen.</summary>
    public int Count => _overlays.Count;

    public void Show()
    {
        Close();
        var names = MonitorPlacement.FriendlyNames();
        foreach (var (number, monitor) in MonitorPlacement.Numbered(MonitorPlacement.Monitors()))
        {
            var overlay = new IdentifyOverlay(number, monitor, names.GetValueOrDefault(monitor.Device));
            overlay.Show();
            _overlays.Add(overlay);
        }
        _timer.Start();
    }

    public void Close()
    {
        _timer.Stop();
        foreach (var overlay in _overlays) overlay.Close();
        _overlays.Clear();
    }
}
