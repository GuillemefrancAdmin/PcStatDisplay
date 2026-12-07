using LibreHardwareMonitor.Hardware.Motherboard.Lpc.EC;

namespace PcStatDisplay.Services;

/// <summary>
/// The ASUS embedded controller sensors of the ProArt X870E-Creator, which LibreHardwareMonitor 0.9.6 doesn't list for
/// this board: CPU, CPU package, motherboard and VRM temperatures and the CPU_OPT fan. The register layout is the
/// "AMD 800 series" one LHM uses for the ROG X870E boards and Linux's asus-ec-sensors uses for this board (bank 0:
/// 0x30-0x33 temperatures in °C, 0xB0-0xB1 fan RPM big-endian). Read through LHM's <see cref="WindowsEmbeddedControllerIO"/>
/// (PawnIO, ISA bus mutex). The values are exposed under "/asus-ec/..." identifiers so sensors.json maps them like any
/// other sensor. Only touched on a board <see cref="Supports"/> recognises: the registers are board specific.
///
/// A read that throws is counted, and after <see cref="MaxFailures"/> in a row the latch closes so the CPU, VRM and
/// CPU OPT tiles show "--". It is not permanent: once <see cref="RetryWindow"/> has passed the EC is read once more,
/// and a read that succeeds reopens the latch, so the tiles come back without a restart of the service.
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

    /// <summary>Failed reads in a row tolerated before the latch closes and the CPU, VRM and CPU OPT tiles show "--".</summary>
    public const int MaxFailures = 10;

    /// <summary>
    /// How long a closed latch waits before the EC is read once more. A read that succeeds after the window clears
    /// the failure count and repopulates the values, so the tiles come back on their own; one that fails re-arms the
    /// window, so a broken EC is not read on every poll and the tiles stay "--" until it works again.
    /// </summary>
    public static readonly TimeSpan RetryWindow = TimeSpan.FromSeconds(60);

    /// <summary>Raw register bytes, in <see cref="Registers"/> order. Throws when the EC cannot be reached -
    /// another tool holding the ISA bus mutex - which is what the failure count counts.</summary>
    readonly Func<ushort[], byte[]> _read;
    readonly Func<DateTime> _clock;
    int _failures;
    DateTime _latchedAt = DateTime.MinValue;   // when the latch closed; DateTime.MinValue until it ever has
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

    /// <summary>The real EC: LHM's <see cref="WindowsEmbeddedControllerIO"/>, and the real clock.</summary>
    public AsusEc() : this(() => DateTime.UtcNow, ReadRegisters) { }

    /// <summary>Tests use their own clock and their own reader, so a failing and a recovering EC can be simulated.</summary>
    internal AsusEc(Func<DateTime> clock, Func<ushort[], byte[]> read)
    {
        _clock = clock;
        _read = read;
    }

    /// <summary>One raw read through LHM's EC IO (PawnIO, ISA bus mutex).</summary>
    static byte[] ReadRegisters(ushort[] registers)
    {
        var data = new byte[registers.Length];
        using (var io = new WindowsEmbeddedControllerIO()) io.Read(registers, data);
        return data;
    }

    /// <summary>
    /// Reads all values. If the EC is busy (another tool holds the bus mutex) the previous values are returned.
    /// After <see cref="MaxFailures"/> failed reads in a row the latch closes and no values are returned; once
    /// <see cref="RetryWindow"/> has passed the EC is read once more, and a read that succeeds reopens it with the
    /// values it returns, so the tiles recover without a restart of the service.
    /// </summary>
    public IReadOnlyDictionary<string, double?> Read()
    {
        if (_failures >= MaxFailures)
        {
            // The latch is closed: nothing is read until the window has passed, so a broken EC is not read on every
            // poll. After it, one attempt only - a successful one reopens the latch, a failed one re-arms it.
            if (_clock() - _latchedAt < RetryWindow) return _last;
            try
            {
                var data = _read(Registers);
                _failures = 0;
                _latchedAt = DateTime.MinValue;
                return _last = Decode(data);
            }
            catch (Exception ex)
            {
                _latchedAt = _clock();               // the window re-arms from here: no retry until it passes again
                Log.Warn($"ASUS EC read failed again after the {RetryWindow.TotalSeconds:n0} s cooldown: {ex.Message}; " +
                        "the CPU, VRM and CPU OPT tiles stay \"--\".");
                return _last;
            }
        }

        try
        {
            var data = _read(Registers);
            _failures = 0;
            return _last = Decode(data);
        }
        catch (Exception ex)
        {
            if (_failures == 0) Log.Warn($"ASUS EC read failed: {ex.Message}");
            if (++_failures >= MaxFailures)
            {
                _latchedAt = _clock();
                Log.Warn($"ASUS EC: {MaxFailures} failed reads in a row; the CPU, VRM and CPU OPT tiles show \"--\" " +
                        $"until it is read again, {RetryWindow.TotalSeconds:n0} s after this.");
                _last = new Dictionary<string, double?>();
            }
            return _last;
        }
    }

    /// <summary>How many reads failed in a row, and whether the latch has closed (used by the tests).</summary>
    internal int Failures => _failures;
    internal bool Latched => _failures >= MaxFailures;
}
