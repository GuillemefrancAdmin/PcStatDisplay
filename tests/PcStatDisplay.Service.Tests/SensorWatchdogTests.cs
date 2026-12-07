using System;
using PcStatDisplay.Services;

namespace PcStatDisplay.Service.Tests;

[Collection("Log")]
public class SensorWatchdogTests
{
    /// <summary>A service that never started its poll loop, so the watchdog can be driven by hand.</summary>
    internal SensorService NewService()
    {
        var service = new SensorService(SensorMap.Empty);
        service.Dispose();
        return service;
    }

    [Fact]
    public void A_loop_that_keeps_moving_is_never_reported()
    {
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var service = NewService();
        service.Clock = () => now;
        service.Progress("update watchdog test moving");

        now += SensorService.StuckAfter - TimeSpan.FromSeconds(1);
        Assert.False(service.WatchOnce());
        Assert.DoesNotContain(Log.Recent, l => l.Contains("watchdog test moving"));
    }

    [Fact]
    public void A_loop_that_stops_moving_names_the_stage_it_is_stuck_in()
    {
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var service = NewService();
        service.Clock = () => now;
        service.Progress("update watchdog test stuck GPU");

        now += SensorService.StuckAfter + TimeSpan.FromSeconds(3);
        Assert.False(service.WatchOnce());        // stuck, but a restart is not justified yet
        Assert.Contains(Log.Recent, l =>
            l.Contains("[ERROR]") && l.Contains("Sensor poll stuck") && l.Contains("watchdog test stuck GPU"));
    }

    [Fact]
    public void A_stuck_loop_is_reported_once_and_gives_up_past_the_hang_limit()
    {
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var service = NewService();
        service.Clock = () => now;
        service.Progress("asus-ec read watchdog test once");

        now += SensorService.StuckAfter + TimeSpan.FromSeconds(1);
        Assert.False(service.WatchOnce());        // first step reports it
        Assert.False(service.WatchOnce());        // repeats stay silent, like the other once-per-identifier lines

        now += SensorService.HangAfter;
        Assert.True(service.WatchOnce());         // far enough past it: the process should end and be restarted
    }

    [Fact]
    public void Progress_while_stuck_clears_the_report()
    {
        var now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var service = NewService();
        service.Clock = () => now;
        service.Progress("update watchdog test slow");

        now += SensorService.StuckAfter + TimeSpan.FromSeconds(1);
        Assert.False(service.WatchOnce());        // reported once

        service.Progress("idle watchdog test resumed");
        now += TimeSpan.FromSeconds(1);
        Assert.False(service.WatchOnce());        // moving again: nothing to report
        Assert.DoesNotContain(Log.Recent, l => l.Contains("watchdog test resumed"));
    }
}
