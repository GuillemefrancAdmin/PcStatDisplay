using System.Globalization;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using PcStatDisplay.Models;
using PcStatDisplay.Theme;

namespace PcStatDisplay.ViewModels;

/// <summary>One GPU card's data: the shared snapshot's reading plus its peaks (VRAM peak converted to MB for the bar).</summary>
/// <summary>What a GPU card's head shows (see GpuHead).</summary>
public sealed record GpuCardModel(string Title, string Subtitle, Color Accent, GpuReading Reading, double? LoadPeak, double? VramPeakMb);

/// <summary>
/// Everything the panel binds to. Sensor data arrives as one snapshot + peaks per tick (a single UI-thread marshal);
/// the clock and uptime are refreshed separately so they tick even when a sensor poll is slow.
/// The parameterless constructor fills in the mock values (designer, `--mock` and `--render`).
/// </summary>
public partial class MainViewModel : ObservableObject
{
    [ObservableProperty] public partial PanelSnapshot Snapshot { get; set; }
    [ObservableProperty] public partial Peaks Peaks { get; set; }
    [ObservableProperty] public partial GpuCardModel Gpu1Card { get; set; }
    [ObservableProperty] public partial GpuCardModel Gpu2Card { get; set; }
    [ObservableProperty] public partial double? MemoryPeakMb { get; set; }
    [ObservableProperty] public partial string ModelLine { get; set; }
    [ObservableProperty] public partial string UptimeText { get; set; }
    [ObservableProperty] public partial string DateText { get; set; }
    [ObservableProperty] public partial string TimeText { get; set; }
    /// <summary>Shown on the panel when something needs the user's attention (sensor service missing, a failed menu action); null hides it.</summary>
    [ObservableProperty] public partial string? Notice { get; set; }

    public MainViewModel() : this(live: false) { }

    /// <param name="live">true: start empty ("--") and wait for real readings; false: show the mock values.</param>
    public MainViewModel(bool live)
    {
        Snapshot = PanelSnapshot.Empty;
        Peaks = Peaks.None;
        Gpu1Card = Gpu2Card = null!;
        ModelLine = UptimeText = DateText = TimeText = "";
        if (live)
        {
            ApplySnapshot(PanelSnapshot.Empty, Peaks.None);
            return;
        }
        ApplySnapshot(MockData.Snapshot, MockData.Peaks);
        ApplyModel(MockData.Model);
        ApplyClock(MockData.Now, MockData.Uptime);
    }

    public void ApplySnapshot(PanelSnapshot snapshot, Peaks peaks)
    {
        Snapshot = snapshot;
        Peaks = peaks;
        Gpu1Card = new GpuCardModel("GPU 1 · Asus RTX 5060 Ti", "GPU 1  ·  16 GB GDDR7", Palette.Gpu1, snapshot.Gpu1,
            peaks.Gpu1Load, peaks.Gpu1VramPercent / 100 * GpuReading.VramTotalMb);
        Gpu2Card = new GpuCardModel("GPU 2 · Gigabyte RTX 5060 Ti", "GPU 2  ·  16 GB GDDR7", Palette.Gpu2, snapshot.Gpu2,
            peaks.Gpu2Load, peaks.Gpu2VramPercent / 100 * GpuReading.VramTotalMb);
        MemoryPeakMb = peaks.MemoryPercent / 100 * PanelSnapshot.MemoryTotalMb;
    }

    /// <summary>
    /// Sensor-service state from <see cref="SensorFeed"/>: when not live, sensor tiles go back to "--" (peaks stay, as
    /// they are "since the panel started") and the notice says why.
    /// </summary>
    public void ApplyFeedState(bool live, string? notice)
    {
        if (!live && Snapshot != PanelSnapshot.Empty) ApplySnapshot(PanelSnapshot.Empty, Peaks);
        _feedNotice = notice;
        Notice = _actionNotice ?? _feedNotice;
    }

    string? _feedNotice, _actionNotice;

    /// <summary>
    /// The result of a menu action (e.g. a failed service restart). It takes priority over the feed notice until
    /// <see cref="ClearActionNotice"/>, which the window calls after <see cref="ActionNoticeDuration"/>.
    /// </summary>
    public void ShowActionNotice(string text)
    {
        _actionNotice = text;
        Notice = text;
    }

    public void ClearActionNotice()
    {
        _actionNotice = null;
        Notice = _feedNotice;
    }

    public static readonly TimeSpan ActionNoticeDuration = TimeSpan.FromSeconds(10);

    public void ApplyModel(LmStudioState state) => ModelLine = state.ModelLine;

    public void ApplyClock(DateTime now, TimeSpan uptime)
    {
        UptimeText = Format.Uptime(uptime);
        DateText = now.ToString("d", CultureInfo.CurrentCulture);
        TimeText = Display.Clock(now);
    }
}
