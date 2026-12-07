using System;
using LibreHardwareMonitor.Hardware;
using PcStatDisplay.Services;

namespace PcStatDisplay.Service.Tests;

[Collection("Log")]
public class SensorStorageTests
{
    /// <summary>
    /// The drive sensors are refreshed on their own thread, because one refresh of them can take tens of seconds.
    /// The polling thread reads them from the table that thread publishes, so a slow drive never stops the other
    /// tiles from updating.
    /// </summary>
    [Fact]
    public void Drive_tiles_read_the_table_the_storage_thread_published()
    {
        var service = new SensorService(SensorMap.Parse("""
            { "storage1.read": "/nvme/1/throughput/54", "storage1.temp": "/nvme/1/temperature/0" }
            """));

        service._storageValues = new Dictionary<string, SensorService.RawSensorValue>(StringComparer.Ordinal)
        {
            ["/nvme/1/throughput/54"] = new(3 * 1024 * 1024, SensorType.Throughput),   // 3 MB/s
            ["/nvme/1/temperature/0"] = new(57f, SensorType.Temperature),
        };

        var snapshot = service.Poll();
        service.Dispose();

        Assert.Equal(3.0, snapshot.Drive1.ReadMBs);
        Assert.Equal(57.0, snapshot.Drive1.Temp);
        Assert.Null(snapshot.Drive1.WriteMBs);   // unmapped tile stays blank
    }

    [Fact]
    public void A_drive_refresh_that_never_ran_leaves_the_drive_tiles_blank()
    {
        var service = new SensorService(SensorMap.Parse("""{ "storage2.read": "/nvme/0/throughput/54" }"""));
        var snapshot = service.Poll();
        service.Dispose();

        Assert.Null(snapshot.Drive2.ReadMBs);
    }

    [Fact]
    public void A_disabled_drive_switch_leaves_nothing_for_the_storage_thread_to_read()
    {
        var map = SensorMap.Parse("""{ "storage.enabled": false, "storage1.temp": "/nvme/1/temperature/0" }""");
        Assert.False(map.StorageEnabled);

        var service = new SensorService(map);
        Assert.False(service.StorageHardwareEnabled);
        service.Dispose();
    }
}
