using System.IO;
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

public class AsusEcTests
{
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
