using System.Globalization;
using System.IO;
using System.Text;
using LibreHardwareMonitor.Hardware;

namespace PcStatDisplay.Services;

/// <summary>
/// `PcStatDisplay.Service.exe --dump`: lists every hardware item and sensor (name, type, identifier, value) so
/// sensors.json can be filled in. Prints to the console and writes sensors-dump.txt next to the exe. Safe to run while
/// the service is running: LibreHardwareMonitor serializes driver access between processes.
/// </summary>
public static class SensorDump
{
    public const string FileName = "sensors-dump.txt";

    public static int Run()
    {
        string text;
        try
        {
            text = Build();
        }
        catch (Exception ex)
        {
            text = $"Sensor dump failed: {ex}";
        }

        string path = Path.Combine(AppContext.BaseDirectory, FileName);
        try { File.WriteAllText(path, text, Encoding.UTF8); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { path = $"(not written: {ex.Message})"; }

        Console.Out.Write(text);
        Console.Out.WriteLine($"Written to {path}");
        return 0;
    }

    public static string Build()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"PcStatDisplay sensor dump  {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"Elevated: {Elevation.IsElevated}");
        if (!Elevation.IsElevated)
            sb.AppendLine("WARNING: not running as administrator; CPU and motherboard (SuperIO) sensors will be missing.");
        sb.AppendLine("Format: hardware -> [sub-hardware] -> sensor (type) identifier = value");
        sb.AppendLine();

        var computer = new Computer
        {
            IsCpuEnabled = true,
            IsGpuEnabled = true,
            IsMotherboardEnabled = true,
            IsMemoryEnabled = true,
            IsStorageEnabled = true,
            IsNetworkEnabled = true,
            IsControllerEnabled = true,
        };
        try
        {
            computer.Open();
            // Two passes: some rate sensors (network, disk throughput) only have a value after the second update.
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var hw in computer.Hardware) UpdateAll(hw);
                if (pass == 0) Thread.Sleep(1000);
            }
            foreach (var hw in computer.Hardware) Append(sb, hw, 0);
            AppendAsusEc(sb, computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Motherboard)?.Name);
        }
        finally
        {
            computer.Close();
        }
        return sb.ToString();
    }

    /// <summary>The ASUS EC values PcStatDisplay reads itself (see <see cref="AsusEc"/>), on the boards it supports.</summary>
    static void AppendAsusEc(StringBuilder sb, string? board)
    {
        if (!AsusEc.Supports(board)) return;
        var values = new AsusEc().Read();
        sb.AppendLine($"ASUS embedded controller (read by PcStatDisplay, not LibreHardwareMonitor)  {board}");
        foreach (var (id, name, type) in AsusEc.Sensors)
        {
            string value = values.TryGetValue(id, out var v) && v is { } x ? x.ToString("0.###", CultureInfo.InvariantCulture) : "null";
            sb.AppendLine($"  -> {name} ({type}) {id} = {value}");
        }
        sb.AppendLine();
    }

    static void UpdateAll(IHardware hw)
    {
        hw.Update();
        foreach (var sub in hw.SubHardware) UpdateAll(sub);
    }

    static void Append(StringBuilder sb, IHardware hw, int depth)
    {
        string indent = new(' ', depth * 2);
        sb.AppendLine($"{indent}{(depth == 0 ? "" : "[sub] ")}{hw.Name}  ({hw.HardwareType})  {hw.Identifier}");
        foreach (var s in hw.Sensors.OrderBy(s => s.SensorType).ThenBy(s => s.Index))
        {
            string value = s.Value is { } v ? v.ToString("0.###", CultureInfo.InvariantCulture) : "null";
            sb.AppendLine($"{indent}  -> {s.Name} ({s.SensorType}) {s.Identifier} = {value}");
        }
        foreach (var sub in hw.SubHardware) Append(sb, sub, depth + 1);
        if (depth == 0) sb.AppendLine();
    }
}
