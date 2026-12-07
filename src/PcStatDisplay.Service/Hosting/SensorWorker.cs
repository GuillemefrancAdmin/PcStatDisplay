using Microsoft.Extensions.Hosting.WindowsServices;
using PcStatDisplay.Services;

namespace PcStatDisplay.Hosting;

/// <summary>Runs the 1 s sensor loop for the lifetime of the service and hands every snapshot to the pipe publisher.</summary>
public sealed class SensorWorker(SensorMap map, SnapshotPublisher publisher, CrashGuard guard) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Log.Info($"Sensor service starting (elevated: {Elevation.IsElevated}, user: {Environment.UserName}, " +
                 $"service: {WindowsServiceHelpers.IsWindowsService()}, pid: {Environment.ProcessId})");
        // The ledger knows whether the previous run stopped cleanly; after enough runs that did not, it stops asking
        // for GPU hardware, which is the only sensor source that calls a third-party native library.
        using var sensors = new SensorService(map, guard.Begin());
        sensors.SnapshotReady += publisher.Publish;
        sensors.Start();
        try { await Task.Delay(Timeout.Infinite, stoppingToken); }
        catch (OperationCanceledException) { }
        // Only a service that was stopped properly gets here; a killed or crashed process never does, and that is
        // exactly what the next start reads back.
        guard.End();
        Log.Info("Sensor service stopping");
    }
}
