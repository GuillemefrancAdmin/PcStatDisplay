using static PcStatDisplay.Hosting.MonitorPlacement;

namespace PcStatDisplay.Hosting;

internal enum LayoutSource { Position, Monitor, Automatic }

/// <summary>How the panel's picture is turned to fit a portrait monitor.</summary>
public enum PanelTurn { None, Clockwise, CounterClockwise }

/// <summary>The panel window's size in physical pixels, and how its picture is turned.</summary>
internal readonly record struct PanelFit(int Width, int Height, PanelTurn Turn)
{
    /// <summary>1280×400, not turned: the panel's own size.</summary>
    public static readonly PanelFit Unscaled = new(PanelWidth, PanelHeight, PanelTurn.None);
}

/// <param name="Warning">Why a saved setting wasn't used (or that no panel-sized monitor was found); null when all is well.</param>
internal sealed record LayoutResult(int X, int Y, LayoutSource Source, string? Warning = null)
{
    public PanelFit Fit { get; init; } = PanelFit.Unscaled;
}

/// <summary>
/// Where the panel goes, in order: the saved dragged position, then the assigned monitor's top-left corner (matched by
/// device name, then by exact bounds), then the automatic placement (the 1280×400 monitor, else a 400×1280 one, or the
/// primary monitor's origin). On its monitor the panel is scaled to the largest size that fits, turned 90° on a portrait
/// monitor (<see cref="Fit"/>); the fallback on the primary monitor stays 1280×400. A dragged position is kept relative to the monitor it was dropped on (saved with it as the assigned
/// monitor), so it survives that monitor moving in the desktop layout, which can happen at a reboot when another
/// monitor comes or goes. Without that monitor, the absolute position is used if it is still on screen.
/// </summary>
internal static class PanelLayout
{
    /// <summary>How much of the panel must be on some monitor for a saved position to count as visible.</summary>
    const int MinVisibleWidth = 64, MinVisibleHeight = 32;

    public static LayoutResult Resolve(PanelSettings settings, IReadOnlyList<MonitorRect> monitors)
    {
        string? warning = null;
        bool turnLeft = settings.PortraitTurnLeft;
        var assigned = settings.Monitor is { } s ? Find(s, monitors) : null;

        if (settings.Position is { } p)
        {
            // Same offset from the monitor's top-left corner as when it was dropped there, fitted to that monitor (or,
            // when it is gone, to the monitor the point is on now).
            var at = assigned is { } a && settings.Monitor is { } was ? new SavedPoint(a.X + p.X - was.X, a.Y + p.Y - was.Y) : p;
            var on = assigned ?? MonitorUnder(at.X, at.Y, monitors);
            var fit = on is { } o ? Fit(o, turnLeft) : PanelFit.Unscaled;
            if (monitors.Any(m => IsVisibleOn(at, fit, m))) return new LayoutResult(at.X, at.Y, LayoutSource.Position) { Fit = fit };
            warning = $"The saved panel position ({p.X}, {p.Y}) is not on any connected monitor; ignoring it.";
        }

        if (settings.Monitor is { } saved)
        {
            if (assigned is { } m) return new LayoutResult(m.X, m.Y, LayoutSource.Monitor, warning) { Fit = Fit(m, turnLeft) };
            warning = $"The saved monitor {saved.Device} ({saved.Width}×{saved.Height} at {saved.X}, {saved.Y}) was not found; using the automatic placement.";
        }

        // The fallback target is 1280×400 at the primary monitor's origin, so fitting it leaves the panel unscaled.
        var (target, found) = Target(monitors);
        warning ??= found ? null : $"No {PanelWidth}×{PanelHeight} or {PanelHeight}×{PanelWidth} monitor found; showing the panel on the primary monitor.";
        return new LayoutResult(target.X, target.Y, LayoutSource.Automatic, warning) { Fit = Fit(target, turnLeft) };
    }

    /// <summary>
    /// The largest panel that fits the monitor without distortion: 1280:400 on a landscape (or square) monitor, turned
    /// to 400:1280 on a portrait one (clockwise unless <paramref name="turnLeft"/>). Never larger than the monitor.
    /// </summary>
    public static PanelFit Fit(MonitorRect m, bool turnLeft = false)
    {
        bool portrait = m.Height > m.Width;
        int pw = portrait ? PanelHeight : PanelWidth, ph = portrait ? PanelWidth : PanelHeight;
        int w, h;
        if ((long)m.Width * ph <= (long)m.Height * pw)
            (w, h) = (m.Width, (int)Math.Round((double)m.Width * ph / pw));       // the monitor's width limits it
        else
            (w, h) = ((int)Math.Round((double)m.Height * pw / ph), m.Height);     // its height does
        var turn = !portrait ? PanelTurn.None : turnLeft ? PanelTurn.CounterClockwise : PanelTurn.Clockwise;
        return new PanelFit(Math.Min(w, m.Width), Math.Min(h, m.Height), turn);
    }

    /// <summary>The connected monitor a saved one refers to: same device name, else same bounds.</summary>
    public static MonitorRect? Find(SavedMonitor saved, IReadOnlyList<MonitorRect> monitors)
    {
        foreach (var m in monitors)
            if (string.Equals(m.Device, saved.Device, StringComparison.OrdinalIgnoreCase)) return m;
        foreach (var m in monitors)
            if (m.X == saved.X && m.Y == saved.Y && m.Width == saved.Width && m.Height == saved.Height) return m;
        return null;
    }

    public static SavedMonitor ToSaved(MonitorRect m) => new(m.Device, m.X, m.Y, m.Width, m.Height);

    /// <summary>The monitor showing most of a panel at (x, y) of the given size (default 1280×400), or null if it is on none.</summary>
    public static MonitorRect? MonitorUnder(int x, int y, IReadOnlyList<MonitorRect> monitors, int width = PanelWidth, int height = PanelHeight)
    {
        MonitorRect? best = null;
        long bestArea = 0;
        foreach (var m in monitors)
        {
            long w = Math.Min(x + width, m.X + m.Width) - Math.Max(x, m.X);
            long h = Math.Min(y + height, m.Y + m.Height) - Math.Max(y, m.Y);
            if (w > 0 && h > 0 && w * h > bestArea) (best, bestArea) = (m, w * h);
        }
        return best;
    }

    static bool IsVisibleOn(SavedPoint p, PanelFit size, MonitorRect m)
    {
        int w = Math.Min(p.X + size.Width, m.X + m.Width) - Math.Max(p.X, m.X);
        int h = Math.Min(p.Y + size.Height, m.Y + m.Height) - Math.Max(p.Y, m.Y);
        return w >= MinVisibleWidth && h >= MinVisibleHeight;
    }
}
