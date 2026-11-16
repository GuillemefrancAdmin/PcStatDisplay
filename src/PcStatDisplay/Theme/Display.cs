namespace PcStatDisplay.Theme;

/// <summary>Panel-wide display choices, saved with the panel settings (see also <see cref="Units"/>).</summary>
public static class Display
{
    /// <summary>Draw the peak markers on the load gauges and the RAM / VRAM bars (Canvas ▸ Show peak markers).</summary>
    public static bool ShowPeaks { get; set; } = true;

    /// <summary>Draw the dashed edit outlines while unlocked: around head stats and free cells (Display ▸ Show edit outlines).</summary>
    public static bool ShowOutlines { get; set; } = true;

    /// <summary>Show the clock as 13:59:59 rather than 1:59:59 PM (Canvas ▸ 24-hour clock).</summary>
    public static bool Clock24h { get; set; }

    /// <summary>The clock text for <paramref name="now"/>, in the chosen format.</summary>
    public static string Clock(DateTime now) =>
        now.ToString(Clock24h ? "HH:mm:ss" : "h:mm:ss tt", System.Globalization.CultureInfo.InvariantCulture);
}
