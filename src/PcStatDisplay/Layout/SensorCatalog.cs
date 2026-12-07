using System.Windows.Media;
using PcStatDisplay.Models;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Layout;

/// <summary>Bar under a secondary card's value: full at <see cref="Max"/>, threshold colours from the limits (none: accent only).</summary>
public sealed record BarSpec(double Max, double? L1 = null, double? L2 = null, double? L3 = null);

/// <summary>
/// One secondary card: a stable <see cref="Id"/> (saved in the layout), its menu <see cref="Group"/> and
/// <see cref="Label"/>, the short <see cref="Name"/> on the card, the unit and accent colour, and where its value comes
/// from: a number from the snapshot (<see cref="Value"/>, <see cref="Decimals"/>, optional bar) or a text property of
/// the view model (<see cref="TextPath"/>).
/// </summary>
public sealed record SensorDef(string Id, string Group, string Label, string Name, string Unit, Color Accent,
    Func<PanelSnapshot, double?>? Value = null, int Decimals = 0, BarSpec? Bar = null, string? TextPath = null)
{
    public bool IsText => TextPath is not null;

    /// <summary>The hardware's rated maximum, in <see cref="Unit"/> (95 °C for the CPU, 180 W for a GPU…); null: unknown.</summary>
    public double? Max { get; init; }

    /// <summary>When set, the value is shown against it ("62 / 95°C"): the card chose Show maximum.</summary>
    public double? ShownMax { get; init; }

    /// <summary>The maximum a card shows by default: the rated one, else the bar's range (fans, loads, drive use).</summary>
    public double? DefaultMax => Max ?? Bar?.Max;
}

/// <summary>
/// Every secondary card the panel can show: all the readings it receives (fans, temperatures, loads, power, memory,
/// storage, network) plus uptime and the LM Studio model. New readings only need an entry here.
/// </summary>
public static class SensorCatalog
{
    public static readonly string[] Groups = ["Fans", "Temperatures", "Load", "Clocks", "Power", "Memory", "Storage", "Network", "Other"];

    /// <summary>The CPU cores with a load reading (cpu.core1 … cpu.core16): the Ryzen 9 9950X3D's 16.</summary>
    public const int CoreCount = 16;

    /// <summary>Neutral grey for chassis fans and system readings.</summary>
    public static readonly Color Neutral = Color.FromRgb(0xA8, 0xB2, 0xC2);

    static readonly BarSpec Usage = new(100, 80, 90, 95);
    static readonly BarSpec Load = new(100, 78, 90, 90);   // like the gauges: yellow from 78 %, red from 90 %
    // memory bars keep their equipment's colour when full (no threshold colours)
    static readonly BarSpec Ram = new(PanelSnapshot.MemoryTotalMb);
    static readonly BarSpec Vram = new(GpuReading.VramTotalMb);

    /// <summary>
    /// The rated maximums of this PC's parts (manufacturer specs): Ryzen 9 9950X3D Tjmax 95 °C and PPT 230 W; RTX 5060 Ti
    /// max GPU temperature 87 °C and 180 W total graphics power; Samsung 990 PRO and Corsair MP700 PRO (2 TB) 70 °C, and
    /// 7450 / 6900 and 12400 / 11800 MB/s sequential read / write. Board, VRM, GPU memory, network and free space have
    /// none: the user sets them on the card.
    /// </summary>
    static readonly Dictionary<string, double> Rated = new()
    {
        ["temp.cpu"] = 95, ["temp.tctl"] = 95, ["temp.ccd1"] = 95, ["temp.ccd2"] = 95, ["gpu1.temp"] = 87, ["gpu2.temp"] = 87, ["drive1.temp"] = 70, ["drive2.temp"] = 70,
        ["cpu.power"] = 230, ["gpu1.power"] = 180, ["gpu2.power"] = 180, ["gpu1.limit"] = 100, ["gpu2.limit"] = 100,
        ["drive1.read"] = 7450, ["drive1.write"] = 6900, ["drive2.read"] = 12400, ["drive2.write"] = 11800,
    };

    // after Rated: static fields are initialised in order
    public static readonly IReadOnlyList<SensorDef> All = Build();
    static readonly Dictionary<string, SensorDef> ById = All.ToDictionary(d => d.Id);

    public static SensorDef? Find(string? id) => id is not null && ById.TryGetValue(id, out var d) ? d : null;
    public static bool IsKnown(string id) => ById.ContainsKey(id);

    static List<SensorDef> Build()
    {
        Color cpu = Palette.Cpu, g1 = Palette.Gpu1, g2 = Palette.Gpu2, mem = Palette.Mem, net = Palette.Net, d1 = Palette.Drive1, d2 = Palette.Drive2;
        var list = new List<SensorDef>
        {
            Fan("fan.aio", "AIO pump", "AIO pump", cpu, s => s.FanAio, 4000),
            Fan("fan.cpu", "CPU fan", "CPU fan", cpu, s => s.FanCpu),
            Fan("fan.cpuopt", "CPU OPT fan", "CPU OPT", cpu, s => s.FanCpuOpt),
            Fan("fan.chassis3", "Chassis 3", "Chassis 3", Neutral, s => s.FanChassis3),
            Fan("fan.chassis5", "Chassis 5", "Chassis 5", Neutral, s => s.FanChassis5),
            Fan("gpu1.fan", "GPU 1 fan", "GPU 1 fan", g1, s => s.Gpu1.FanRpm, 3500),
            Fan("gpu2.fan", "GPU 2 fan", "GPU 2 fan", g2, s => s.Gpu2.FanRpm, 3500),

            Temp("temp.cpu", "CPU", "CPU", cpu, s => s.CpuTemp),
            Temp("temp.tctl", "CPU Tctl", "Tctl", cpu, s => s.CpuTctl),
            Temp("temp.ccd1", "CPU CCD1", "CCD1", cpu, s => s.Ccd1Temp),
            Temp("temp.ccd2", "CPU CCD2", "CCD2", cpu, s => s.Ccd2Temp),
            Temp("temp.board", "Motherboard", "Board", Neutral, s => s.BoardTemp),
            Temp("temp.vrm", "VRM", "VRM", Neutral, s => s.VrmTemp),
            Temp("gpu1.temp", "GPU 1", "GPU 1", g1, s => s.Gpu1.Temp),
            Temp("gpu1.memtemp", "GPU 1 memory", "GPU 1 mem", g1, s => s.Gpu1.MemoryTemp),
            Temp("gpu2.temp", "GPU 2", "GPU 2", g2, s => s.Gpu2.Temp),
            Temp("gpu2.memtemp", "GPU 2 memory", "GPU 2 mem", g2, s => s.Gpu2.MemoryTemp),
            Temp("drive1.temp", "990 PRO", "990 PRO", d1, s => s.Drive1.Temp),
            Temp("drive2.temp", "MP700 PRO", "MP700 PRO", d2, s => s.Drive2.Temp),

            new("cpu.load", "Load", "CPU", "CPU load", "%", cpu, s => s.CpuLoad, Bar: Load),
            new("gpu1.load", "Load", "GPU 1", "GPU 1 load", "%", g1, s => s.Gpu1.Load, Bar: Load),
            new("gpu2.load", "Load", "GPU 2", "GPU 2 load", "%", g2, s => s.Gpu2.Load, Bar: Load),

            Clock("cpu.clock", "CPU clock", "CPU clock", cpu, s => s.CpuClockGHz),
            Clock("gpu1.clock", "GPU 1 clock", "GPU 1 clock", g1, s => s.Gpu1.ClockGHz),
            Clock("gpu2.clock", "GPU 2 clock", "GPU 2 clock", g2, s => s.Gpu2.ClockGHz),

            new("cpu.power", "Power", "CPU package", "CPU W", " W", cpu, s => s.CpuPower),
            new("gpu1.power", "Power", "GPU 1 board", "GPU 1 W", " W", g1, s => s.Gpu1.Power),
            new("gpu2.power", "Power", "GPU 2 board", "GPU 2 W", " W", g2, s => s.Gpu2.Power),
            new("gpu1.limit", "Power", "GPU 1 power limit", "GPU 1 limit", "%", g1, s => s.Gpu1.PowerLimit),
            new("gpu2.limit", "Power", "GPU 2 power limit", "GPU 2 limit", "%", g2, s => s.Gpu2.PowerLimit),

            new("ram.used", "Memory", "RAM used", "RAM", " MB", mem, s => s.MemoryUsedMb, Bar: Ram),
            new("gpu1.vram", "Memory", "GPU 1 VRAM used", "GPU 1 VRAM", " MB", g1, s => s.Gpu1.VramUsedMb, Bar: Vram),
            new("gpu2.vram", "Memory", "GPU 2 VRAM used", "GPU 2 VRAM", " MB", g2, s => s.Gpu2.VramUsedMb, Bar: Vram),
        };
        for (int n = 1; n <= CoreCount; n++)
        {
            int core = n;   // each card reads its own core
            list.Add(new($"cpu.core{n}", "Load", $"CPU core {n}", $"Core {n}", "%", cpu, s => s.CoreLoad(core), Bar: Load));
        }
        foreach (var (n, name, d) in new (int, string, Func<PanelSnapshot, DriveReading>)[] { (1, "990", s => s.Drive1), (2, "MP700", s => s.Drive2) })
        {
            string drive = n == 1 ? "990 PRO" : "MP700 PRO";
            Color dc = n == 1 ? d1 : d2;
            list.Add(new($"drive{n}.read", "Storage", $"{drive} read", $"{name} read", " MB/s", dc, s => d(s).ReadMBs, 1));
            list.Add(new($"drive{n}.write", "Storage", $"{drive} write", $"{name} write", " MB/s", dc, s => d(s).WriteMBs, 1));
            list.Add(new($"drive{n}.used", "Storage", $"{drive} used", $"{name} used", "%", dc, s => d(s).UsedPercent, Bar: Usage));
            list.Add(new($"drive{n}.free", "Storage", $"{drive} free", $"{name} free", " GB", dc, s => d(s).FreeGb));
        }
        list.Add(new("net.down", "Network", "Download", "Net ▼", " KB/s", net, s => s.NetDownKBs, 1));
        list.Add(new("net.up", "Network", "Upload", "Net ▲", " KB/s", net, s => s.NetUpKBs, 1));
        list.Add(new("sys.clock", "Other", "Clock", "Clock", "", Palette.Text, TextPath: "TimeText"));
        list.Add(new("sys.date", "Other", "Date", "Date", "", Neutral, TextPath: "DateText"));
        list.Add(new("sys.uptime", "Other", "Uptime", "Uptime", "", Neutral, TextPath: "UptimeText"));
        list.Add(new("lmstudio.model", "Other", "LM Studio model", "LM Studio", "", Palette.Ai, TextPath: "ModelLine"));
        return list.Select(d => Rated.TryGetValue(d.Id, out var max) ? d with { Max = max } : d).ToList();
    }


    static SensorDef Fan(string id, string label, string name, Color accent, Func<PanelSnapshot, double?> value, double max = 2500) =>
        new(id, "Fans", label, name, " rpm", accent, value, Bar: new BarSpec(max));

    static SensorDef Clock(string id, string label, string name, Color accent, Func<PanelSnapshot, double?> value) =>
        new(id, "Clocks", label, name, " GHz", accent, value, 2);

    static SensorDef Temp(string id, string label, string name, Color accent, Func<PanelSnapshot, double?> value) =>
        new(id, "Temperatures", label, name, "°C", accent, value);
}
