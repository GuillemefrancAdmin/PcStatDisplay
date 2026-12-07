using System.IO;
using LibreHardwareMonitor.Hardware;
using PcStatDisplay.Models;
using PcStatDisplay.Services;

namespace PcStatDisplay.Service.Tests;

public class NetworkSelectorTests
{
    const string Eth = "/nic/%7BA1A385F0-A7CD-45B4-8275-37E2C3ACCBEF%7D";
    const string EthQos = "/nic/%7B74879FF4-D5F4-11F1-838A-806E6F6E6963%7D";
    const string Tail = "/nic/%7B37217669-42DA-4657-A55B-0D995D328250%7D";
    const string Down = "/nic/%7B4811F449-7D1A-4A51-9C05-AACE848E7AC4%7D";

    static readonly HashSet<string> Active = new(StringComparer.OrdinalIgnoreCase)
        { "{A1A385F0-A7CD-45B4-8275-37E2C3ACCBEF}", "{37217669-42DA-4657-A55B-0D995D328250}" };

    [Fact]
    public void Busiest_active_adapter_wins_and_filter_drivers_are_skipped()
    {
        var nics = new List<NicRates>
        {
            new(EthQos, "Ethernet-QoS Packet Scheduler-0000", 9_000_000, 0),   // no Windows interface
            new(Down, "Ethernet 2", 50_000, 0),                                 // not Up
            new(Eth, "Ethernet", 3_000_000, 100_000),
            new(Tail, "Tailscale", 1_000, 0),
        };
        Assert.Equal("Ethernet", NetworkSelector.Select(nics, Active, null, null)!.Name);
    }

    [Fact]
    public void Pinned_adapter_overrides_traffic()
    {
        var nics = new List<NicRates> { new(Eth, "Ethernet", 3_000_000, 0), new(Tail, "Tailscale", 0, 0) };
        Assert.Equal("Tailscale", NetworkSelector.Select(nics, Active, "tailscale", null)!.Name);
    }

    [Fact]
    public void Idle_keeps_previous_pick()
    {
        var nics = new List<NicRates> { new(Tail, "Tailscale", 0, 0), new(Eth, "Ethernet", 0, 0) };
        Assert.Equal("Ethernet", NetworkSelector.Select(nics, Active, null, Eth)!.Name);
    }

    [Fact]
    public void Filter_driver_layers_are_not_active_interfaces()
    {
        var names = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().ToDictionary(n => n.Id, n => n.Name);
        foreach (var id in NetworkSelector.ActiveInterfaceIds())
            Assert.DoesNotMatch("Filter-0000|Packet Scheduler", names[id]);
    }

    [Fact]
    public void Small_blip_elsewhere_does_not_switch_but_real_traffic_does()
    {
        var blip = new List<NicRates> { new(Eth, "Ethernet", 0, 0), new(Tail, "Tailscale", 300, 0) };
        Assert.Equal("Ethernet", NetworkSelector.Select(blip, Active, null, Eth)!.Name);

        var busy = new List<NicRates> { new(Eth, "Ethernet", 1_000, 0), new(Tail, "Tailscale", 5_000_000, 0) };
        Assert.Equal("Tailscale", NetworkSelector.Select(busy, Active, null, Eth)!.Name);
    }

    [Fact]
    public void Interface_id_is_unescaped() =>
        Assert.Equal("{A1A385F0-A7CD-45B4-8275-37E2C3ACCBEF}", NetworkSelector.InterfaceId(Eth));
}

public class DriveStatsTests
{
    [Fact]
    public void System_drive_matches_DriveInfo()
    {
        string root = Path.GetPathRoot(Environment.SystemDirectory)!;
        var d = new DriveInfo(root);
        var (used, free) = DriveStats.Read(root);
        Assert.Equal(d.TotalFreeSpace / DriveStats.BytesPerGb, free!.Value, 1);
        Assert.InRange(used!.Value, 0, 100);
    }

    [Fact]
    public void Missing_drive_gives_nulls() => Assert.Equal((null, null), DriveStats.Read("Q:\\"));
}

[Collection("Log")]
public class AsusEcTests
{
    /// <summary>The raw bytes a healthy EC hands back: 0x30-0x33 temperatures, 0xB0-0xB1 fan RPM.</summary>
    static readonly byte[] Raw = [33, 44, 30, 49, 0x04, 0x8B];

    /// <summary>A reader that throws when the EC cannot be reached, the way a held ISA bus mutex does.</summary>
    static Func<ushort[], byte[]> Busy() => _ => throw new InvalidOperationException("The EC bus mutex is held");

    [Fact]
    public void Decodes_temperatures_and_big_endian_fan()
    {
        var v = AsusEc.Decode([33, 44, 30, 49, 0x04, 0x8B]);
        Assert.Equal(33, v["/asus-ec/temperature/cpu"]);
        Assert.Equal(44, v["/asus-ec/temperature/cpu-package"]);
        Assert.Equal(30, v["/asus-ec/temperature/motherboard"]);
        Assert.Equal(49, v["/asus-ec/temperature/vrm"]);
        Assert.Equal(1163, v["/asus-ec/fan/cpu-opt"]);
    }

    [Fact]
    public void Absent_readings_are_null_but_a_stopped_fan_is_zero()
    {
        var v = AsusEc.Decode([0, 0xFF, 30, 49, 0, 0]);
        Assert.Null(v["/asus-ec/temperature/cpu"]);
        Assert.Null(v["/asus-ec/temperature/cpu-package"]);
        Assert.Equal(0, v["/asus-ec/fan/cpu-opt"]);
        Assert.Null(AsusEc.Decode([30, 30, 30, 30, 0xFF, 0xFF])["/asus-ec/fan/cpu-opt"]);
    }

    [Theory]
    [InlineData("ASUS ProArt X870E-CREATOR WIFI", true)]
    [InlineData("ASUS ROG STRIX X870E-E GAMING WIFI", false)]
    [InlineData(null, false)]
    public void Only_the_known_board_is_read(string? board, bool expected) => Assert.Equal(expected, AsusEc.Supports(board));

    [Fact]
    public void Ten_failed_reads_close_the_latch_and_blank_the_tiles()
    {
        DateTime now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var ec = new AsusEc(() => now, Busy());

        for (int i = 0; i < AsusEc.MaxFailures; i++) ec.Read();   // the EC keeps failing

        Assert.True(ec.Latched);                        // the failure count reached MaxFailures
        Assert.Equal(AsusEc.MaxFailures, ec.Failures);
        Assert.Empty(ec.Read());                            // CPU, VRM and CPU OPT tiles now show "--"
        Assert.Contains(Log.Recent, l => l.Contains("failed reads in a row"));
    }

    [Fact]
    public void A_readable_ec_reopens_the_latch_without_a_restart()
    {
        DateTime now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        bool readable = false;
        var ec = new AsusEc(() => now, _ => readable ? Raw : throw new InvalidOperationException("The EC bus mutex is held"));

        for (int i = 0; i < AsusEc.MaxFailures; i++) ec.Read();   // the latch closes, tiles blank
        Assert.True(ec.Latched);

        now += AsusEc.RetryWindow;                                // the cooldown has passed
        readable = true;                                          // the EC is readable again

        var v = ec.Read();
        Assert.False(ec.Latched);                                 // it reopened on its own, no restart needed
        Assert.Equal(0, ec.Failures);
        Assert.Equal(5, v.Count);                                 // every tile is back
        Assert.Equal(33, v["/asus-ec/temperature/cpu"]);
        Assert.Equal(1163, v["/asus-ec/fan/cpu-opt"]);
    }

    [Fact]
    public void A_failed_retry_stays_blanked_and_does_not_retry_before_the_window()
    {
        DateTime now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var ec = new AsusEc(() => now, Busy());

        for (int i = 0; i < AsusEc.MaxFailures; i++) ec.Read();   // the latch closes, tiles blank
        Assert.True(ec.Latched);

        now += AsusEc.RetryWindow;                                // the cooldown passed: one attempt only
        Assert.Empty(ec.Read());                               // it failed again, tiles still "--"
        Assert.Empty(ec.Read());                               // no second attempt before the window passes again
        Assert.True(ec.Latched);                                  // the latch never reopened
        Assert.Contains(Log.Recent, l => l.Contains("read failed again"));
    }

    [Fact]
    public void Shipped_map_uses_only_known_ec_identifiers()
    {
        var map = SensorMap.Load(Path.Combine(AppContext.BaseDirectory, "sensors.json"));
        var ecIds = map.Tiles.Values.Where(id => id.StartsWith(AsusEc.Prefix)).ToList();
        Assert.Equal(3, ecIds.Count);
        Assert.All(ecIds, id => Assert.Contains(AsusEc.Sensors, s => s.Id == id));
    }
}

[Collection("Log")]
public class LogRotationTests
{
    [Fact]
    public void Writing_3_MB_keeps_at_most_two_files_of_about_2_MB()
    {
        string dir = Path.Combine(Path.GetTempPath(), "PcStatDisplayLogTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        string previous = Log.FilePath;
        try
        {
            Log.FilePath = Path.Combine(dir, "service.log");
            string chunk = new('x', 1000);
            for (int i = 0; i < 3 * 1024; i++) Log.Info(chunk);   // ~3 MB

            var files = Directory.GetFiles(dir);
            Assert.Equal(2, files.Length);
            Assert.Contains(Path.Combine(dir, "service.log.1"), files);
            long total = files.Sum(f => new FileInfo(f).Length);
            Assert.InRange(total, Log.MaxBytes, 2 * Log.MaxBytes + 2048);
        }
        finally
        {
            Log.FilePath = previous;
            Directory.Delete(dir, true);
        }
    }
}

/// <summary>The readings added with protocol v2: per-core loads averaged from their threads, clocks in GHz, CCD temperatures.</summary>
[Collection("Log")]
public class SensorReadingTests
{
    static PanelSnapshot Poll(string json, Dictionary<string, SensorService.RawSensorValue> values)
    {
        var service = new SensorService(SensorMap.Parse(json));
        service._storageValues = new Dictionary<string, SensorService.RawSensorValue>(values, StringComparer.Ordinal);
        try { return service.Poll(); }
        finally { service.Dispose(); }
    }

    [Fact]
    public void A_core_reads_the_average_of_its_threads()
    {
        var s = Poll("""
            {
              "cpu.core1.load": ["/amdcpu/0/load/2", "/amdcpu/0/load/3"],
              "cpu.core2.load": ["/amdcpu/0/load/4", "/amdcpu/0/load/5"],
              "cpu.core3.load": ["/amdcpu/0/load/6", "/amdcpu/0/load/7"]
            }
            """, new()
        {
            ["/amdcpu/0/load/2"] = new(10f, SensorType.Load), ["/amdcpu/0/load/3"] = new(30f, SensorType.Load),
            ["/amdcpu/0/load/4"] = new(50f, SensorType.Load),                                       // one thread missing
        });

        Assert.NotNull(s.CpuCoreLoads);
        Assert.Equal(SensorMap.CoreCount, s.CpuCoreLoads!.Count);
        Assert.Equal(20.0, s.CoreLoad(1));
        Assert.Equal(50.0, s.CoreLoad(2));   // the thread that has a value
        Assert.Null(s.CoreLoad(3));          // neither has
        Assert.Null(s.CoreLoad(16));         // unmapped
    }

    [Fact]
    public void No_core_mapped_gives_no_core_list()
    {
        var s = Poll("""{ "cpu.load": "/amdcpu/0/load/0" }""", new());
        Assert.Null(s.CpuCoreLoads);
    }

    [Fact]
    public void Clocks_are_shown_in_GHz_and_CCDs_in_degrees()
    {
        var s = Poll("""
            { "cpu.clock": "/amdcpu/0/clock/1", "gpu1.clock": "/gpu-nvidia/0/clock/0",
              "cpu.ccd1.temp": "/amdcpu/0/temperature/3", "cpu.ccd2.temp": "/amdcpu/0/temperature/4" }
            """, new()
        {
            ["/amdcpu/0/clock/1"] = new(5045f, SensorType.Clock),
            ["/gpu-nvidia/0/clock/0"] = new(2850f, SensorType.Clock),
            ["/amdcpu/0/temperature/3"] = new(28.875f, SensorType.Temperature),
            ["/amdcpu/0/temperature/4"] = new(34.75f, SensorType.Temperature),
        });

        Assert.Equal(5.045, s.CpuClockGHz!.Value, 3);
        Assert.Equal(2.85, s.Gpu1.ClockGHz!.Value, 3);
        Assert.Null(s.Gpu2.ClockGHz);
        Assert.Equal(28.875, s.Ccd1Temp);
        Assert.Equal(34.75, s.Ccd2Temp);
    }
}
