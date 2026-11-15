using LibreHardwareMonitor.Hardware.Motherboard.Lpc.EC;

namespace PcStatDisplay.Services;

/// <summary>
/// The ASUS embedded controller sensors of the ProArt X870E-Creator, which LibreHardwareMonitor 0.9.6 doesn't list for
/// this board: CPU, CPU package, motherboard and VRM temperatures and the CPU_OPT fan. The register layout is the
/// "AMD 800 series" one LHM uses for the ROG X870E boards and Linux's asus-ec-sensors uses for this board (bank 0:
/// 0x30-0x33 temperatures in °C, 0xB0-0xB1 fan RPM big-endian). Read through LHM's <see cref="WindowsEmbeddedControllerIO"/>
/// (PawnIO, ISA bus mutex). The values are exposed under "/asus-ec/..." identifiers so sensors.json maps them like any
/// other sensor. Only touched on a board <see cref="Supports"/> recognises: the registers are board specific.
/// </summary>
public sealed class AsusEc
{
    public const string Prefix = "/asus-ec/";

    static readonly ushort[] Registers = [0x30, 0x31, 0x32, 0x33, 0xB0, 0xB1];

    /// <summary>Identifier, display name and type of each value, in <see cref="Decode"/> order.</summary>
    public static readonly (string Id, string Name, string Type)[] Sensors =
    [
        (Prefix + "temperature/cpu", "CPU", "Temperature"),
        (Prefix + "temperature/cpu-package", "CPU Package", "Temperature"),
        (Prefix + "temperature/motherboard", "Motherboard", "Temperature"),
        (Prefix + "temperature/vrm", "VRM", "Temperature"),
        (Prefix + "fan/cpu-opt", "CPU_OPT", "Fan"),
    ];

    const int MaxFailures = 10;
    int _failures;
    IReadOnlyDictionary<string, double?> _last = new Dictionary<string, double?>();

    public static bool Supports(string? boardName) =>
        boardName?.Contains("ProArt X870E-CREATOR", StringComparison.OrdinalIgnoreCase) == true;

    /// <summary>Raw register bytes (in <see cref="Registers"/> order) → values; out-of-range readings become null.</summary>
    public static Dictionary<string, double?> Decode(byte[] data)
    {
        static double? Temp(byte b) => b is 0 or > 125 ? null : b;   // 0x00 / 0xFF: sensor absent or read failed
        int rpm = (data[4] << 8) | data[5];
        return new Dictionary<string, double?>(StringComparer.Ordinal)
        {
            [Sensors[0].Id] = Temp(data[0]),
            [Sensors[1].Id] = Temp(data[1]),
            [Sensors[2].Id] = Temp(data[2]),
            [Sensors[3].Id] = Temp(data[3]),
            [Sensors[4].Id] = rpm == 0xFFFF ? null : rpm,
        };
    }

    /// <summary>
    /// Reads all values. If the EC is busy (another tool holds the bus mutex) the previous values are returned; after
    /// <see cref="MaxFailures"/> failures in a row it stops trying and returns no values.
    /// </summary>
    public IReadOnlyDictionary<string, double?> Read()
    {
        if (_failures >= MaxFailures) return _last;
        try
        {
            var data = new byte[Registers.Length];
            using (var io = new WindowsEmbeddedControllerIO()) io.Read(Registers, data);
            _failures = 0;
            return _last = Decode(data);
        }
        catch (Exception ex)
        {
            if (_failures == 0) Log.Warn($"ASUS EC read failed: {ex.Message}");
            if (++_failures >= MaxFailures)
            {
                Log.Warn($"ASUS EC: {MaxFailures} failed reads in a row; CPU, VRM and CPU OPT tiles show \"--\" until restart.");
                _last = new Dictionary<string, double?>();
            }
            return _last;
        }
    }
}
