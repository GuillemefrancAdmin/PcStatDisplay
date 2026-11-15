using System.Globalization;

namespace PcStatDisplay.Theme;

/// <summary>Value formatting for the panel. A missing reading is always "--" (the unit still follows).</summary>
public static class Format
{
    public const string Missing = "--";
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Number(double? value, int decimals = 0) =>
        value is { } v && double.IsFinite(v)
            ? Math.Round(v, decimals, MidpointRounding.AwayFromZero).ToString("F" + decimals, Inv)
            : Missing;

    /// <summary>A temperature measured in °C, in the unit chosen (<see cref="Units"/>).</summary>
    public static string Temp(double? v) => Number(Units.Temperature(v)) + Units.TemperatureUnit;
    public static string Watts(double? v) => Number(v, 2) + " W";
    public static string Mb(double? v) => Number(v) + " MB";
    public static string Gb(double? v) => Number(v) + " GB";
    public static string KBs(double? v) => Number(v, 1) + " KB/s";
    public static string MBs(double? v) => Number(v, 1) + " MB/s";
    public static string Rpm(double? v) => Number(v) + " RPM";
    public static string Percent(double? v) => Number(v) + "%";

    /// <summary>Format by name, for the XAML converter: int, 1, 2, temp, tempnum (the number only), w, mb, gb, kbs, mbs, rpm, pct.</summary>
    public static string ByKind(double? v, string? kind) => kind switch
    {
        "1" => Number(v, 1),
        "2" => Number(v, 2),
        "temp" => Temp(v),
        "tempnum" => Number(Units.Temperature(v)),
        "w" => Watts(v),
        "mb" => Mb(v),
        "gb" => Gb(v),
        "kbs" => KBs(v),
        "mbs" => MBs(v),
        "rpm" => Rpm(v),
        "pct" => Percent(v),
        _ => Number(v),
    };

    /// <summary>Uptime as hh:mm:ss, with a "Nd " prefix from one day on.</summary>
    public static string Uptime(TimeSpan t) =>
        t.Days > 0 ? $"{t.Days}d {t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
}
