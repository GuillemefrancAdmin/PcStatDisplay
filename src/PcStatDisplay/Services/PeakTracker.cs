using PcStatDisplay.Models;

namespace PcStatDisplay.Services;

/// <summary>
/// Highest value of each peak-marked metric since the app started (replaces peak-helper.ps1). Nothing is persisted,
/// so a restart starts every peak from its first reading. A missing reading leaves the peak unchanged.
/// </summary>
public sealed class PeakTracker
{
    public Peaks Current { get; private set; } = Peaks.None;

    public Peaks Update(PanelSnapshot s)
    {
        var p = Current;
        Current = new Peaks(
            CpuLoad: Max(p.CpuLoad, s.CpuLoad),
            Gpu1Load: Max(p.Gpu1Load, s.Gpu1.Load),
            Gpu2Load: Max(p.Gpu2Load, s.Gpu2.Load),
            MemoryPercent: Max(p.MemoryPercent, s.MemoryPercent),
            Gpu1VramPercent: Max(p.Gpu1VramPercent, s.Gpu1.VramPercent),
            Gpu2VramPercent: Max(p.Gpu2VramPercent, s.Gpu2.VramPercent));
        return Current;
    }

    static double? Max(double? peak, double? reading) =>
        reading is not { } r || !double.IsFinite(r) ? peak
        : peak is { } p ? Math.Max(p, r)
        : r;
}
