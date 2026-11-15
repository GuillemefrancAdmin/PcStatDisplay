namespace PcStatDisplay.Theme;

/// <summary>
/// The units the panel shows readings in. Temperatures are measured in °C; with <see cref="Fahrenheit"/> on (Canvas ▸
/// Temperatures in °F, saved with the panel settings) every temperature is shown in °F. Network speeds are measured in
/// KB/s; with <see cref="Megabits"/> on they are shown in Mbit/s (× 8 / 1000).
/// </summary>
public static class Units
{
    public const string Celsius = "°C";
    /// <summary>The unit network speeds are measured in.</summary>
    public const string KBs = " KB/s";

    /// <summary>Show network speeds in Mbit/s rather than KB/s (Canvas ▸ Network in Mbit/s).</summary>
    public static bool Megabits { get; set; }

    /// <summary>Show temperatures in °F rather than °C.</summary>
    public static bool Fahrenheit { get; set; }

    public static bool IsTemperature(string? unit) => unit == Celsius;

    /// <summary>The temperature unit shown: °C or °F.</summary>
    public static string TemperatureUnit => Fahrenheit ? "°F" : Celsius;

    /// <summary>A temperature in °C as shown.</summary>
    public static double? Temperature(double? celsius) => Fahrenheit && celsius is { } c ? c * 9 / 5 + 32 : celsius;

    /// <summary>A reading and its unit as shown: temperatures converted to the chosen unit, everything else as is.</summary>
    public static (double? Value, string Unit) Shown(double? value, string unit) =>
        IsTemperature(unit) ? (Temperature(value), TemperatureUnit)
        : unit == KBs && Megabits ? (value * 8 / 1000, " Mbit/s")
        : (value, unit);
}
