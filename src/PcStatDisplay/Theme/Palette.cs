using System.Windows.Media;

namespace PcStatDisplay.Theme;

/// <summary>gen_panel.py palette, for code that picks colours (thresholds). Colors.xaml holds the same values for XAML.</summary>
public static class Palette
{
    public static readonly Color Bg = Hex("#07090E");
    public static readonly Color Card = Hex("#10141D");
    public static readonly Color CardEdge = Hex("#1F2633");
    public static readonly Color Divider = Hex("#56637A");
    public static readonly Color Grid = Hex("#1A202B");
    public static readonly Color Text = Hex("#F2F5FA");
    public static readonly Color Muted = Hex("#7D8799");
    public static readonly Color Dim = Hex("#2A3140");
    public static readonly Color Cpu = Hex("#FF6A3D");
    public static readonly Color Gpu1 = Hex("#7BD321");
    public static readonly Color Gpu2 = Hex("#FF4F86");
    public static readonly Color Ai = Hex("#5B8CFF");
    public static readonly Color Mem = Hex("#B48CFF");
    public static readonly Color Net = Hex("#2ED3F0");
    /// <summary>The two drives (990 PRO, MP700 PRO): each its own colour, apart from the network's cyan.</summary>
    public static readonly Color Drive1 = Hex("#3DE0B0");
    public static readonly Color Drive2 = Hex("#6FA8FF");
    public static readonly Color Warn1 = Hex("#FFD23F");
    public static readonly Color Warn2 = Hex("#FF9F1C");
    public static readonly Color Hot = Hex("#FF3B3B");

    static Color Hex(string hex) => (Color)ColorConverter.ConvertFromString(hex);
}

/// <summary>Threshold colour steps shared by bars and gauges (same limits as the AIDA64 panel).</summary>
public static class Thresholds
{
    /// <summary>Gauge fill: accent, then yellow from 78% of the range, red from 90%.</summary>
    public const double GaugeWarn = 0.78, GaugeDanger = 0.90;

    public static Color GaugeFill(double fraction, Color accent) =>
        fraction >= GaugeDanger ? Palette.Hot : fraction >= GaugeWarn ? Palette.Warn1 : accent;

    /// <summary>Bar fill: accent below <paramref name="l1"/>, then yellow, orange (≥ l2), red (≥ l3). No limits = always accent.</summary>
    public static Color BarFill(double value, Color accent, double? l1, double? l2, double? l3) =>
        value >= l3 ? Palette.Hot : value >= l2 ? Palette.Warn2 : value >= l1 ? Palette.Warn1 : accent;
}
