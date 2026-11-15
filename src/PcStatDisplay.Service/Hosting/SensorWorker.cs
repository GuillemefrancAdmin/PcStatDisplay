using Microsoft.Extensions.Hosting.WindowsServices;
using PcStatDisplay.Services;

namespace PcStatDisplay.Hosting;

/// <summary>Runs the 1 s sensor loop for the lifetime of the service and hands every snapshot to the pipe publisher.</summary>
public sealed class SensorWorker(SensorMap map, SnapshotPublisher publisher) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Log.Info($"Sensor service starting (elevated: {Elevation.IsElevated}, user: {Environment.UserName}, " +
                 $"service: {WindowsServiceHelpers.IsWindowsService()})");
        using var sensors = new SensorService(map);
        sensors.SnapshotReady += publisher.Publish;
        sensors.Start();
        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { }
        Log.Info("Sensor service stopping");
    }
}
