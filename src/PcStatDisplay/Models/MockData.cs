namespace PcStatDisplay.Models;

/// <summary>
/// Plausible readings (taken from the original AIDA64 panel, docs/reference-panel.png) for the designer, `--mock`
/// and `--render`.
/// </summary>
public static class MockData
{
    public static PanelSnapshot Snapshot { get; } = new()
    {
        CpuLoad = 6,
        CpuTemp = 47,
        CpuTctl = 58,
        Ccd1Temp = 41,
        Ccd2Temp = 44,
        CpuClockGHz = 5.05,
        CpuCoreLoads = [12, 3, 0, 1, 0, 0, 2, 0, 18, 6, 0, 1, 4, 0, 0, 1],
        CpuPower = 61.61,
        BoardTemp = 34,
        VrmTemp = 54,
        MemoryUsedMb = 11924,
        Gpu1 = new GpuReading(Load: 0, Temp: 32, MemoryTemp: 48, Power: 6.04, PowerLimit: 3, VramUsedMb: 251, FanRpm: 0, ClockGHz: 0.21),
        Gpu2 = new GpuReading(Load: 0, Temp: 31, MemoryTemp: 46, Power: 5.69, PowerLimit: 3, VramUsedMb: 291, FanRpm: 0, ClockGHz: 0.21),
        Drive1 = new DriveReading(UsedPercent: 46, FreeGb: 1014, ReadMBs: 33.1, WriteMBs: 1.6, Temp: 41),
        Drive2 = new DriveReading(UsedPercent: 81, FreeGb: 363, ReadMBs: 0.0, WriteMBs: 0.0, Temp: 48),
        NetDownKBs = 0.0,
        NetUpKBs = 0.0,
        FanAio = 2950,
        FanCpu = 1080,
        FanCpuOpt = 1339,
        FanChassis3 = 944,
        FanChassis5 = 1096,
    };

    /// <summary>Illustrative peaks, so the ticks and peak lines show in mock renders.</summary>
    public static Peaks Peaks { get; } = new(CpuLoad: 96, Gpu1Load: 81, Gpu2Load: 64, MemoryPercent: 61, Gpu1VramPercent: 71, Gpu2VramPercent: 33);

    public static LmStudioState Model { get; } = new LmStudioState.Loaded("gemma-4-26b-a4b-it", "Q4_K_M", 32768);

    public static TimeSpan Uptime { get; } = new(7, 27, 45);
    public static DateTime Now { get; } = new(2026, 11, 1, 7, 30, 27);
}
