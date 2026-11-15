using PcStatDisplay.Hosting;

namespace PcStatDisplay.Tests;

public class ScreenRotationDriverTests
{
    [Fact]
    public void Every_monitor_on_this_pc_accepts_both_turns()
    {
        // CDS_TEST: the driver is asked, nothing on screen changes.
        foreach (var m in MonitorPlacement.Monitors())
        {
            Assert.Null(ScreenRotation.Test(m.Device, clockwise: true));
            Assert.Null(ScreenRotation.Test(m.Device, clockwise: false));
        }
    }
}

public class MonitorIdentityTests
{
    [Fact]
    public void Every_monitor_on_this_pc_has_a_distinct_hardware_path()
    {
        var infos = MonitorPlacement.MonitorInfos();
        var monitors = MonitorPlacement.Monitors();
        Assert.All(monitors, m => Assert.False(string.IsNullOrEmpty(infos[m.Device].DevicePath), m.Device));
        Assert.Equal(monitors.Count, monitors.Select(m => infos[m.Device].DevicePath).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Current_orientation_is_readable_and_can_be_set_again()
    {
        foreach (var m in MonitorPlacement.Monitors())
        {
            int? o = ScreenRotation.Current(m.Device);
            Assert.InRange(o ?? -1, 0, 3);
            Assert.Null(ScreenRotation.TestOrientation(m.Device, o!.Value));   // CDS_TEST: nothing changes on screen
        }
    }
}
