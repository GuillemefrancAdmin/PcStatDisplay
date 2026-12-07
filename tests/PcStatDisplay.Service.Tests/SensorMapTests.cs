using System.IO;
using PcStatDisplay.Services;

namespace PcStatDisplay.Service.Tests;

[Collection("Log")]
public class SensorMapTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("pcstat-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    string Write(string content)
    {
        string path = Path.Combine(_dir, SensorMap.FileName);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void Valid_file_maps_tiles_and_options()
    {
        var map = SensorMap.Load(Write("""
            {
              // comments are allowed
              "cpu.load": "/amdcpu/0/load/0",
              "board.temp": "/lpc/nct6799d/0/temperature/1",
              "vrm.temp": null,
              "network.adapter": "Ethernet",
              "window.topmost": true,
            }
            """));

        Assert.Equal("/amdcpu/0/load/0", map["cpu.load"]);
        Assert.Equal("/lpc/nct6799d/0/temperature/1", map["board.temp"]);
        Assert.Null(map["vrm.temp"]);
        Assert.Null(map["gpu1.load"]);
        Assert.Equal("Ethernet", map.NetworkAdapter);
        // window.topmost moved to the panel's --topmost switch: accepted, logged as ignored, not an unknown key.
        Assert.Contains(Log.Recent, l => l.Contains("[INFO]") && l.Contains("\"window.topmost\" is ignored"));
        Assert.DoesNotContain(Log.Recent, l => l.Contains("unknown key \"window.topmost\""));
    }

    [Fact]
    public void Missing_file_gives_empty_map_and_warning()
    {
        var map = SensorMap.Load(Path.Combine(_dir, "nope.json"));

        Assert.Empty(map.Tiles);
        Assert.Null(map["cpu.load"]);
        Assert.Contains(Log.Recent, l => l.Contains("[WARN]") && l.Contains("not found"));
    }

    [Fact]
    public void Malformed_file_gives_empty_map_and_error()
    {
        var map = SensorMap.Load(Write("{ \"cpu.load\": \"/amdcpu/0/load/0\" "));

        Assert.Empty(map.Tiles);
        Assert.Contains(Log.Recent, l => l.Contains("[ERROR]") && l.Contains("could not be read"));
    }

    [Fact]
    public void Non_object_root_gives_empty_map()
    {
        var map = SensorMap.Load(Write("[1, 2, 3]"));

        Assert.Empty(map.Tiles);
    }

    [Fact]
    public void Unknown_keys_and_bad_values_are_ignored_with_warnings()
    {
        var map = SensorMap.Load(Write("""
            { "cpu.lod": "/amdcpu/0/load/0", "gpu1.load": 42, "gpu2.load": "/gpu-nvidia/1/load/0" }
            """));

        Assert.Null(map["cpu.lod"]);
        Assert.Null(map["gpu1.load"]);
        Assert.Equal("/gpu-nvidia/1/load/0", map["gpu2.load"]);
        Assert.Contains(Log.Recent, l => l.Contains("unknown key \"cpu.lod\""));
        Assert.Contains(Log.Recent, l => l.Contains("\"gpu1.load\" must be"));
    }

    [Fact]
    public void A_tile_may_list_several_identifiers()
    {
        var map = SensorMap.Load(Write("""
            { "cpu.core1.load": ["/amdcpu/0/load/2", "/amdcpu/0/load/3"], "cpu.clock": "/amdcpu/0/clock/1" }
            """));

        Assert.Equal(["/amdcpu/0/load/2", "/amdcpu/0/load/3"], map.IdsOf("cpu.core1.load"));
        Assert.Equal("/amdcpu/0/load/2", map["cpu.core1.load"]);          // the first one
        Assert.Equal("/amdcpu/0/load/2", map.Tiles["cpu.core1.load"]);
        Assert.Equal(["/amdcpu/0/clock/1"], map.IdsOf("cpu.clock"));
        Assert.Empty(map.IdsOf("cpu.core2.load"));
        Assert.Equal(3, map.AllIds.Count());
    }

    [Theory]
    [InlineData("""{ "cpu.core1.load": [] }""")]
    [InlineData("""{ "cpu.core1.load": ["/amdcpu/0/load/2", 3] }""")]
    [InlineData("""{ "cpu.core1.load": ["/amdcpu/0/load/2", " "] }""")]
    public void An_empty_or_mixed_array_is_ignored_with_a_warning(string json)
    {
        var map = SensorMap.Load(Write(json));

        Assert.Empty(map.IdsOf("cpu.core1.load"));
        Assert.Contains(Log.Recent, l => l.Contains("\"cpu.core1.load\" must be"));
    }

    [Fact]
    public void The_new_tiles_are_known()
    {
        foreach (var tile in new[] { "cpu.clock", "gpu1.clock", "gpu2.clock", "cpu.ccd1.temp", "cpu.ccd2.temp", "cpu.core1.load", "cpu.core16.load" })
            Assert.Contains(tile, SensorMap.TileIds);
        Assert.DoesNotContain("cpu.core17.load", SensorMap.TileIds);
    }

    [Theory]
    [InlineData("""{ "gpu.enabled": false }""", false)]
    [InlineData("""{ "gpu.enabled": true }""", true)]
    [InlineData("""{ "gpu.enabled": null }""", true)]
    [InlineData("""{ "gpu.enabled": "no" }""", true)]
    public void Gpu_enabled_defaults_to_true(string json, bool expected) =>
        Assert.Equal(expected, SensorMap.Load(Write(json)).GpuEnabled);

    [Theory]
    [InlineData("""{ "storage.enabled": false }""", false)]
    [InlineData("""{ "storage.enabled": true }""", true)]
    [InlineData("""{ "storage.enabled": null }""", true)]
    [InlineData("""{ "storage.enabled": "no" }""", true)]
    public void Storage_enabled_defaults_to_true(string json, bool expected) =>
        Assert.Equal(expected, SensorMap.Load(Write(json)).StorageEnabled);

    [Fact]
    public void Shipped_sensors_json_parses_without_unknown_keys()
    {
        string shipped = Path.Combine(AppContext.BaseDirectory, SensorMap.FileName);
        Assert.True(File.Exists(shipped), "sensors.json should be copied next to the build output");

        var map = SensorMap.Load(shipped);

        Assert.NotEmpty(map.Tiles);
        Assert.All(map.Tiles.Keys, k => Assert.Contains(k, SensorMap.TileIds));
    }
}
