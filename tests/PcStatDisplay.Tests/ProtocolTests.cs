using PcStatDisplay.Models;
using PcStatDisplay.Protocol;

namespace PcStatDisplay.Tests;

public class ProtocolTests
{
    static readonly PanelSnapshot Full = new()
    {
        CpuLoad = 6.4, CpuTemp = 36, CpuTctl = 46.25, Ccd1Temp = 28.875, Ccd2Temp = 34.75, CpuClockGHz = 5.045,
        CpuCoreLoads = [0, 1.28, null, 12.5, 100], CpuPower = 41.5, BoardTemp = 30, VrmTemp = 49,
        MemoryUsedMb = 11924.5,
        Gpu1 = new GpuReading(Load: 1, Temp: 33.6, MemoryTemp: 44, Power: 6.51, PowerLimit: 3, VramUsedMb: 250.8, FanRpm: 0, ClockGHz: 2.85),
        Gpu2 = new GpuReading(Load: 2, Temp: 32.5, MemoryTemp: 44, Power: 6.38, PowerLimit: 3, VramUsedMb: 274.2, FanRpm: 1500),
        Drive1 = new DriveReading(UsedPercent: 46, FreeGb: 1014.2, ReadMBs: 33.1, WriteMBs: 1.6, Temp: 41),
        Drive2 = new DriveReading(UsedPercent: 81, FreeGb: 363, ReadMBs: 0, WriteMBs: 0, Temp: 48),
        NetDownKBs = 18300.5, NetUpKBs = 0.3,
        FanAio = 1904, FanCpu = 1009.7, FanCpuOpt = 1326, FanChassis3 = 941, FanChassis5 = 980,
    };

    [Fact]
    public void Full_snapshot_round_trips_as_one_ndjson_line()
    {
        var sent = new SnapshotEnvelope(SensorProtocol.Version, 42, new DateTimeOffset(2026, 11, 1, 17, 30, 0, TimeSpan.Zero), Full);
        string line = SensorProtocol.Serialize(sent);

        Assert.DoesNotContain('\n', line);
        Assert.StartsWith("{\"v\":2,\"seq\":42,", line);
        var ok = Assert.IsType<EnvelopeResult.Ok>(SensorProtocol.Parse(line));
        // the core list is a new list after the trip (records compare lists by reference): compared on its own
        Assert.Equal(Full.CpuCoreLoads, ok.Envelope.Snapshot.CpuCoreLoads);
        Assert.Equal(sent with { Snapshot = Full with { CpuCoreLoads = null } },
            ok.Envelope with { Snapshot = ok.Envelope.Snapshot with { CpuCoreLoads = null } });
    }

    [Fact]
    public void Missing_readings_stay_null()
    {
        var line = SensorProtocol.Serialize(new SnapshotEnvelope(SensorProtocol.Version, 1, DateTimeOffset.UtcNow, PanelSnapshot.Empty));
        var ok = Assert.IsType<EnvelopeResult.Ok>(SensorProtocol.Parse(line));
        Assert.Null(ok.Envelope.Snapshot.CpuLoad);
        Assert.Null(ok.Envelope.Snapshot.Gpu2.Temp);
        Assert.Null(ok.Envelope.Snapshot.CpuCoreLoads);
        Assert.Null(ok.Envelope.Snapshot.CoreLoad(1));
        Assert.Equal(PanelSnapshot.Empty, ok.Envelope.Snapshot);
    }

    [Fact]
    public void Other_version_is_a_mismatch_not_an_error()
    {
        // A future shape this build can't deserialize must still be recognised by its version.
        var result = SensorProtocol.Parse("""{"v":3,"seq":1,"at":"2026-11-01T00:00:00Z","snapshot":{"cpu":{"load":5}}}""");
        Assert.Equal(3, Assert.IsType<EnvelopeResult.VersionMismatch>(result).Version);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"seq":1}""")]
    [InlineData("""{"v":2,"seq":1,"at":"2026-11-01T00:00:00Z"}""")]
    [InlineData("""{"v":2,"seq":"x","at":"2026-11-01T00:00:00Z","snapshot":{}}""")]
    public void Malformed_lines_are_invalid(string line) =>
        Assert.IsType<EnvelopeResult.Invalid>(SensorProtocol.Parse(line));
}
