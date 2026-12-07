using System.IO;
using PcStatDisplay.Hosting;
using PcStatDisplay.Services;

// --dump: list every sensor for sensors.json, then exit (no host, no service).
if (args.Contains("--dump", StringComparer.OrdinalIgnoreCase))
    return SensorDump.Run();

// Machine-wide log: the service runs as LocalSystem, the user reads it from ProgramData.
string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PcStatDisplay");
Directory.CreateDirectory(logDir);
Log.FilePath = Path.Combine(logDir, "service.log");

// --reset-crash-guard: forget the crash ledger, so the GPU hardware is tried again. Used once the cause is fixed.
if (args.Contains("--reset-crash-guard", StringComparer.OrdinalIgnoreCase))
{
    new CrashGuard().Reset();
    return 0;
}

// One process at a time. The Service Control Manager does not start a second copy of a running service, but a
// foreground run from a console, a service deleted while its process was still alive, and the restart-on-failure rule
// racing the install script's own Start-Service all can. Two publishers on one pipe name is what makes the panel's
// readings jump, so the process that cannot take the lock file says so and leaves rather than fighting for it.
var singleInstance = new SingleInstanceGuard();
if (!singleInstance.TryAcquire())
{
    Log.Warn($"Another sensor service process already holds the service lock file; this one (pid " +
             $"{Environment.ProcessId}) exits.");
    // Not 0: this process served nothing, and a clean exit code would hide that from sc.exe query and from the panel.
    return 1;
}

// Under the Service Control Manager this runs as the PcStatDisplaySensors service; started from a console it runs
// in the foreground until Ctrl+C (debugging; needs an elevated console for the CPU and motherboard sensors).
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = PcStatDisplay.Protocol.SensorProtocol.ServiceName);
builder.Services.AddSingleton(_ => SensorMap.LoadDefault());
builder.Services.AddSingleton(_ => new CrashGuard());
builder.Services.AddSingleton<SnapshotPublisher>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<SnapshotPublisher>());
builder.Services.AddHostedService<SensorWorker>();

builder.Build().Run();
singleInstance.Release();
return 0;
