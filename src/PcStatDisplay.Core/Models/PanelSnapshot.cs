using System.Text.Json.Serialization;

namespace PcStatDisplay.Models;

/// <summary>Per-GPU readings. Null = no reading (shown as "--").</summary>
public sealed record GpuReading(
    double? Load = null,
    double? Temp = null,
    double? MemoryTemp = null,
    double? Power = null,
    double? PowerLimit = null,
    double? VramUsedMb = null,
    double? FanRpm = null)
{
    public const double VramTotalMb = 16384;
    [JsonIgnore]
    public double? VramPercent => VramUsedMb / VramTotalMb * 100;
}

/// <summary>Per-drive readings: capacity from the file system, rates and temperature from LHM.</summary>
public sealed record DriveReading(
    double? UsedPercent = null,
    double? FreeGb = null,
    double? ReadMBs = null,
    double? WriteMBs = null,
    double? Temp = null);

/// <summary>Every reading on the panel, taken at the same moment. A plain value object built once per tick.</summary>
public sealed record PanelSnapshot
{
    public const double MemoryTotalMb = 65536;

    public double? CpuLoad { get; init; }
    public double? CpuTemp { get; init; }
    public double? CpuTctl { get; init; }
    public double? CpuPower { get; init; }
    public double? BoardTemp { get; init; }
    public double? VrmTemp { get; init; }

    public double? MemoryUsedMb { get; init; }
    [JsonIgnore]
    public double? MemoryPercent => MemoryUsedMb / MemoryTotalMb * 100;

    public GpuReading Gpu1 { get; init; } = new();
    public GpuReading Gpu2 { get; init; } = new();

    /// <summary>990 PRO (C:)</summary>
    public DriveReading Drive1 { get; init; } = new();
    /// <summary>MP700 PRO (D:)</summary>
    public DriveReading Drive2 { get; init; } = new();

    public double? NetDownKBs { get; init; }
    public double? NetUpKBs { get; init; }

    public double? FanAio { get; init; }
    public double? FanCpu { get; init; }
    public double? FanCpuOpt { get; init; }
    public double? FanChassis3 { get; init; }
    public double? FanChassis5 { get; init; }

    public static PanelSnapshot Empty { get; } = new();
}

/// <summary>Running maxima since app start, in percent (VRAM and memory as % of their totals).</summary>
public sealed record Peaks(
    double? CpuLoad = null,
    double? Gpu1Load = null,
    double? Gpu2Load = null,
    double? MemoryPercent = null,
    double? Gpu1VramPercent = null,
    double? Gpu2VramPercent = null)
{
    public static Peaks None { get; } = new();
}
