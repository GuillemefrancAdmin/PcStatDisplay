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

// Under the Service Control Manager this runs as the PcStatDisplaySensors service; started from a console it runs
// in the foreground until Ctrl+C (debugging; needs an elevated console for the CPU and motherboard sensors).
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService(o => o.ServiceName = PcStatDisplay.Protocol.SensorProtocol.ServiceName);
builder.Services.AddSingleton(_ => SensorMap.LoadDefault());
builder.Services.AddSingleton<SnapshotPublisher>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<SnapshotPublisher>());
builder.Services.AddHostedService<SensorWorker>();

builder.Build().Run();
return 0;
