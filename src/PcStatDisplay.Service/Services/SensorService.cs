using LibreHardwareMonitor.Hardware;
using PcStatDisplay.Models;

namespace PcStatDisplay.Services;

/// <summary>
/// Owns the LibreHardwareMonitor <see cref="Computer"/> and, on its own background loop (1 s PeriodicTimer), updates
/// the hardware and builds one <see cref="PanelSnapshot"/> per tick from the sensors.json mapping. All LHM access stays
/// on that loop; the UI only ever sees immutable snapshots. Drive hardware is the exception: it is refreshed on a
/// second thread, because one refresh of it can take tens of seconds and a poll loop that waits for it publishes
/// nothing that long, which blanks the whole panel.
/// </summary>
public sealed class SensorService : IDisposable
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    static readonly TimeSpan LookupRefresh = TimeSpan.FromSeconds(30);   // NICs and drives can come and go

    /// <summary>A poll tick that has not moved on in this long is reported, with the stage it is sitting in.</summary>
    public static readonly TimeSpan StuckAfter = TimeSpan.FromSeconds(20);

    /// <summary>Past this the loop counts as hung: the process gives up, so the service manager restarts it and
    /// <see cref="CrashGuard"/> sees an unclean run. A hung service is otherwise invisible to both of them.</summary>
    public static readonly TimeSpan HangAfter = TimeSpan.FromSeconds(90);

    /// <summary>Process exit code used when the watchdog gives up on a hung poll loop.</summary>
    public const int ExitCodeStuck = 5;

    /// <summary>Pause between drive refreshes on their own thread. One refresh of its own can take tens of seconds
    /// (LHM re-reads a drive's whole SMART table), so this is a floor on the gap, not a cadence.</summary>
    public static readonly TimeSpan StorageInterval = TimeSpan.FromSeconds(1);

    /// <summary>A drive refresh slower than this is named once in the log: it is why the drive tiles update late.</summary>
    public static readonly TimeSpan SlowStorageAfter = TimeSpan.FromSeconds(5);

    string _stage = "starting";
    DateTime _progress = DateTime.UtcNow;
    bool _stuckReported;
    internal Func<DateTime> Clock = () => DateTime.UtcNow;   // tests drive the watchdog clock

    readonly SensorMap _map;
    readonly Computer _computer;
    readonly CancellationTokenSource _cts = new();
    Dictionary<string, ISensor> _lookup = [];
    DateTime _lookupBuilt = DateTime.MinValue;
    string? _nicId;
    AsusEc? _ec;
    IReadOnlyDictionary<string, double?> _ecValues = new Dictionary<string, double?>();
    int _errors;
    Task? _loop;
    Task? _watch;
    Task? _storage;

    /// <summary>Drive sensor values, published by the storage thread and read by the polling thread. Swapped in one
    /// assignment, so a snapshot never sees a half-written table, and the polling thread never touches LHM's drive
    /// objects while they are being written.</summary>
    internal volatile Dictionary<string, RawSensorValue> _storageValues = [];

    /// <summary>Identifiers of the drive hardware, captured on the polling thread after Open(); used so a drive tile
    /// is not reported as matching nothing while its values sit in the table above.</summary>
    volatile HashSet<string> _storageHardware = [];

    /// <summary>Drive identifiers already named once for failing, or for refreshing slowly.</summary>
    readonly HashSet<string> _storageFailed = [];
    readonly HashSet<string> _slowLogged = [];

    /// <summary>
    /// The GPU hardware is the only part of LHM that calls a third-party native library (nvml.dll, which the NVIDIA
    /// driver drops in System32). A fault inside it is an access violation in native code: it takes the process down
    /// without running any managed catch, which is why a bad GPU read shows up as a service crash rather than a
    /// "Sensor poll failed" line. Both sensors.json ("gpu.enabled": false) and <see cref="CrashGuard"/> can turn it
    /// off; the GPU tiles then show "--".
    /// </summary>
    public SensorService(SensorMap map, bool gpuAllowed = true)
    {
        _map = map;
        _computer = new Computer
        {
            // Only the hardware the panel reads: keeps the 1 s poll cheap.
            IsCpuEnabled = true,
            IsGpuEnabled = map.GpuEnabled && gpuAllowed,
            IsMotherboardEnabled = true,
            IsMemoryEnabled = true,
            IsStorageEnabled = map.StorageEnabled,
            IsNetworkEnabled = true,
        };
    }

    /// <summary>What the poll loop would actually read: the GPU hardware, as sensors.json and the guard allow it.</summary>
    internal bool GpuHardwareEnabled => _computer.IsGpuEnabled;

    /// <summary>Whether the drive hardware is refreshed at all, as sensors.json allows it. The storage thread has
    /// nothing to publish when it is off, so the drive tiles show "--".</summary>
    internal bool StorageHardwareEnabled => _computer.IsStorageEnabled;

    /// <summary>Raised on the polling thread once per tick.</summary>
    public event Action<PanelSnapshot>? SnapshotReady;

    public void Start()
    {
        _loop ??= Task.Factory.StartNew(() => RunAsync(_cts.Token), TaskCreationOptions.LongRunning).Unwrap();
        _watch ??= Task.Run(() => WatchAsync(_cts.Token));
    }

    /// <summary>
    /// Runs beside the poll loop. A loop that is stuck inside a native call cannot report its own state, and neither
    /// the service manager (the process is still running) nor <see cref="CrashGuard"/> (the process has not exited)
    /// notices, so the panel simply goes blank. This thread names the stage the loop is sitting in and, once the loop
    /// is far enough past it, ends the process so the service manager restarts it.
    /// </summary>
    async Task WatchAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Task.Delay(Interval, ct).ConfigureAwait(false); }
            catch (OperationCanceledException) { break; }
            if (!WatchOnce()) continue;
            Log.Error($"Sensor poll stuck in \"{_stage}\" for {(Clock() - _progress).TotalSeconds:n0} s; " +
                      "ending the process so the service manager restarts it");
            Environment.Exit(ExitCodeStuck);
        }
    }

    /// <summary>One watchdog step: reports a stuck loop once, and says when it is far enough past the point to give up.</summary>
    internal bool WatchOnce()
    {
        var stuck = Clock() - _progress;
        if (stuck < StuckAfter)
        {
            _stuckReported = false;
            return false;
        }
        if (!_stuckReported)
        {
            _stuckReported = true;
            Log.Error($"Sensor poll stuck: no snapshot for {stuck.TotalSeconds:n0} s, last stage \"{_stage}\".");
        }
        return stuck >= HangAfter;
    }

    /// <summary>Marks the poll loop as making progress and names the stage it is in, for the watchdog's message.</summary>
    internal void Progress(string stage)
    {
        _stage = stage;
        _progress = Clock();
    }

    async Task RunAsync(CancellationToken ct)
    {
        try
        {
            Progress("opening the hardware list");
            _computer.Open();
            _storageHardware = [.. _computer.Hardware
                .Where(h => h.HardwareType == HardwareType.Storage)
                .Select(h => h.Identifier.ToString())];
            _storage ??= Task.Run(() => StorageAsync(_cts.Token));
            using var timer = new PeriodicTimer(Interval);
            do
            {
                PanelSnapshot snapshot;
                try
                {
                    snapshot = Poll();
                    _errors = 0;
                }
                catch (Exception ex)
                {
                    if (_errors++ < 3) Log.Error("Sensor poll failed", ex);
                    snapshot = PanelSnapshot.Empty;
                }
                SnapshotReady?.Invoke(snapshot);
                Progress("idle");
            }
            while (await timer.WaitForNextTickAsync(ct).ConfigureAwait(false));
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Log.Error("Sensor service stopped", ex);
        }
        finally
        {
            // Closing the hardware while a drive refresh is still inside its SMART read would race it. The refresh
            // gets a short window to finish; when it does not, the hardware is left open and the process exit cleans
            // it up, which is what a service stop that runs out of patience ends up doing anyway.
            if (StorageStopped()) _computer.Close();
        }
    }

    /// <summary>Updates every enabled hardware item and builds a snapshot. Call only from the polling loop.</summary>
    public PanelSnapshot Poll()
    {
        // Drive hardware is left to the storage thread: one refresh of it can take tens of seconds, and this loop
        // publishing nothing for that long is exactly what blanks every tile on the panel.
        foreach (var hw in _computer.Hardware)
            if (hw.HardwareType != HardwareType.Storage) Update(hw);
        Progress("sensor lookup");
        if (DateTime.UtcNow - _lookupBuilt > LookupRefresh) RebuildLookup();
        if (_ec is not null)
        {
            Progress("asus-ec read");
            _ecValues = _ec.Read();
        }

        Progress("drive stats");
        var c = DriveStats.Read(@"C:\");
        var d = DriveStats.Read(@"D:\");
        Progress("network rates");
        var (down, up) = NetworkRates();

        return new PanelSnapshot
        {
            CpuLoad = Read("cpu.load"),
            CpuTemp = Read("cpu.temp"),
            CpuTctl = Read("cpu.tctl"),
            Ccd1Temp = Read("cpu.ccd1.temp"),
            Ccd2Temp = Read("cpu.ccd2.temp"),
            CpuClockGHz = Read("cpu.clock"),
            CpuCoreLoads = CoreLoads(),
            CpuPower = Read("cpu.power"),
            BoardTemp = Read("board.temp"),
            VrmTemp = Read("vrm.temp"),
            MemoryUsedMb = Read("memory.used"),
            Gpu1 = Gpu(1),
            Gpu2 = Gpu(2),
            Drive1 = new DriveReading(c.UsedPercent, c.FreeGb, Read("storage1.read"), Read("storage1.write"), Read("storage1.temp")),
            Drive2 = new DriveReading(d.UsedPercent, d.FreeGb, Read("storage2.read"), Read("storage2.write"), Read("storage2.temp")),
            NetDownKBs = down / 1024,
            NetUpKBs = up / 1024,
            FanAio = Read("fan.aio"),
            FanCpu = Read("fan.cpu"),
            FanCpuOpt = Read("fan.cpuopt"),
            FanChassis3 = Read("fan.chassis3"),
            FanChassis5 = Read("fan.chassis5"),
        };
    }

    GpuReading Gpu(int n) => new(
        Load: Read($"gpu{n}.load"),
        Temp: Read($"gpu{n}.temp"),
        MemoryTemp: Read($"gpu{n}.temp.memory"),
        Power: Read($"gpu{n}.power"),
        PowerLimit: Read($"gpu{n}.power.limit"),
        VramUsedMb: Read($"gpu{n}.vram.used"),
        FanRpm: Read($"gpu{n}.fan"),
        ClockGHz: Read($"gpu{n}.clock"));

    /// <summary>Each core's load (the average of its threads), core 1 first; null when no core tile is mapped.</summary>
    IReadOnlyList<double?>? CoreLoads()
    {
        var loads = Enumerable.Range(1, SensorMap.CoreCount).Select(n => Read(SensorMap.CoreTile(n))).ToList();
        return Enumerable.Range(1, SensorMap.CoreCount).Any(n => _map.IdsOf(SensorMap.CoreTile(n)).Count > 0) ? loads : null;
    }

    /// <summary>
    /// One hardware item failing must not blank the whole panel: the others keep their values. The first failure of an
    /// identifier is logged, repeats are silent, because a broken sensor would otherwise fill the log every second.
    /// </summary>
    void Update(IHardware hw)
    {
        Progress("update " + hw.Identifier);
        try { UpdateTree(hw); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_failed.Add(hw.Identifier.ToString()))
                Log.Warn($"{hw.Identifier} could not be updated: {ex.GetType().Name}: {ex.Message}");
        }
    }

    static void UpdateTree(IHardware hw)
    {
        hw.Update();
        foreach (var sub in hw.SubHardware) UpdateTree(sub);
    }

    /// <summary>
    /// Refreshes the drive hardware on its own thread. LHM's storage update re-reads a drive's whole SMART table
    /// (DiskInfoToolkit), which takes seconds per drive; a poll loop that waits for it publishes nothing that long,
    /// and the panel then blanks every tile, CPU and GPU included. Waiting here costs only the drive tiles, which
    /// update as often as the drives allow, and the watchdog stops mistaking that wait for a hung service.
    /// </summary>
    async Task StorageAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            RefreshStorage();
            try { await Task.Delay(StorageInterval, ct).ConfigureAwait(false); }
            catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>One drive refresh: update the drive hardware, then hand its values to the polling thread as a finished
    /// table. Published per drive, so a slow drive delays only its own tiles, and a drive that fails keeps the values
    /// published last time instead of blanking the panel.</summary>
    void RefreshStorage()
    {
        var published = _storageValues;
        foreach (var hw in _computer.Hardware)
        {
            if (hw.HardwareType != HardwareType.Storage) continue;
            if (!UpdateStorage(hw)) continue;

            var next = new Dictionary<string, RawSensorValue>(published, StringComparer.Ordinal);
            CollectStorage(hw, next);
            published = _storageValues = next;
        }
    }

    /// <summary>Updates one drive. Timed, because that duration is what the panel's drive tiles are waiting on. False
    /// when it threw.</summary>
    bool UpdateStorage(IHardware hw)
    {
        var started = Clock();
        try { UpdateTree(hw); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (_storageFailed.Add(hw.Identifier.ToString()))
                Log.Warn($"{hw.Identifier} could not be updated: {ex.GetType().Name}: {ex.Message}");
            return false;
        }

        var took = Clock() - started;
        if (took > SlowStorageAfter && _slowLogged.Add(hw.Identifier.ToString()))
            Log.Info($"{hw.Identifier} takes {took.TotalSeconds:n1} s to refresh; the drive tiles update that often.");
        return true;
    }

    void CollectStorage(IHardware hw, Dictionary<string, RawSensorValue> values)
    {
        foreach (var s in hw.Sensors) values[s.Identifier.ToString()] = new RawSensorValue(s.Value, s.SensorType);
        foreach (var sub in hw.SubHardware) CollectStorage(sub, values);
    }

    /// <summary>True when a sensor identifier belongs to a drive, whose values the polling thread reads from the
    /// published table instead of from LHM.</summary>
    bool IsStorageSensor(string id) =>
        _storageHardware.Any(prefix => id.StartsWith(prefix + "/", StringComparison.Ordinal));

    /// <summary>Waits for the drive refresh to finish so the hardware can be closed without racing it. A refresh that
    /// threw counts as finished; one still running does not, and then the hardware is left open on purpose.</summary>
    bool StorageStopped()
    {
        if (_storage is null) return true;
        try
        {
            if (!_storage.Wait(TimeSpan.FromSeconds(10))) return false;
            return true;
        }
        catch (TimeoutException) { return false; }
        catch (AggregateException) { return true; }
    }

    void RebuildLookup()
    {
        var lookup = new Dictionary<string, ISensor>(StringComparer.Ordinal);
        foreach (var hw in _computer.Hardware)
            if (hw.HardwareType != HardwareType.Storage) Collect(hw, lookup);   // drive values come from the table
        _lookup = lookup;
        _lookupBuilt = DateTime.UtcNow;

        // The ASUS EC is only read when this is the board it is known for and sensors.json asks for one of its values.
        string? board = _computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Motherboard)?.Name;
        bool ecMapped = _map.AllIds.Any(t => t.Id.StartsWith(AsusEc.Prefix, StringComparison.Ordinal));
        if (_ec is null && ecMapped && AsusEc.Supports(board))
        {
            _ec = new AsusEc();
            Log.Info($"Reading the ASUS embedded controller of \"{board}\".");
        }

        foreach (var (tile, id) in _map.AllIds)
            if (!(_ec is not null && IsEcSensor(id)) && !lookup.ContainsKey(id) && !IsStorageSensor(id) && _logged.Add($"{tile} {id}"))
                Log.Warn(_map.IdsOf(tile).Count > 1
                    ? $"sensors.json: \"{tile}\" -> \"{id}\" matches no sensor on this system; the tile averages the others."
                    : $"sensors.json: \"{tile}\" -> \"{id}\" matches no sensor on this system; the tile shows \"--\".");
    }

    readonly HashSet<string> _logged = [];
    readonly HashSet<string> _failed = [];

    static bool IsEcSensor(string id) => AsusEc.Sensors.Any(s => s.Id == id);

    static void Collect(IHardware hw, Dictionary<string, ISensor> lookup)
    {
        foreach (var s in hw.Sensors) lookup[s.Identifier.ToString()] = s;
        foreach (var sub in hw.SubHardware) Collect(sub, lookup);
    }

    /// <summary>
    /// A tile's reading in panel units: Data (GB) → MB, Throughput (B/s) → MB/s, Clock (MHz) → GHz; others as LHM
    /// reports them. "/asus-ec/..." identifiers come from <see cref="AsusEc"/> (°C and RPM). A tile listing several
    /// identifiers reads the average of those that have a value (null when none has).
    /// </summary>
    double? Read(string tile)
    {
        var ids = _map.IdsOf(tile);
        if (ids.Count == 1) return ReadId(ids[0]);
        var values = ids.Select(ReadId).OfType<double>().ToList();
        return values.Count > 0 ? values.Average() : null;
    }

    double? ReadId(string id)
    {
        if (id.StartsWith(AsusEc.Prefix, StringComparison.Ordinal)) return _ecValues.GetValueOrDefault(id);
        if (_storageValues.TryGetValue(id, out var stored)) return InPanelUnits(stored.Raw, stored.Type);
        if (!_lookup.TryGetValue(id, out var sensor)) return null;
        return InPanelUnits(sensor.Value, sensor.SensorType);
    }

    static double? InPanelUnits(float? raw, SensorType type) =>
        raw is not { } value || !float.IsFinite(value)
            ? null
            : type switch
            {
                SensorType.Data => value * 1024.0,
                SensorType.Throughput => value / (1024.0 * 1024.0),
                SensorType.Clock => value / 1000.0,
                _ => value,
            };

    /// <summary>One drive sensor's value and unit, copied on the storage thread so the polling thread can convert it
    /// without reading LHM's drive objects while they are being written.</summary>
    internal sealed record RawSensorValue(float? Raw, SensorType Type);

    /// <summary>Download / upload bytes per second of the selected adapter (see <see cref="NetworkSelector"/>).</summary>
    (double? Down, double? Up) NetworkRates()
    {
        var nics = new List<NicRates>();
        foreach (var hw in _computer.Hardware)
        {
            if (hw.HardwareType != HardwareType.Network) continue;
            double? down = null, up = null;
            foreach (var s in hw.Sensors)
            {
                if (s.SensorType != SensorType.Throughput || s.Value is not { } v || !float.IsFinite(v)) continue;
                if (s.Name.StartsWith("Download", StringComparison.OrdinalIgnoreCase)) down = v;
                else if (s.Name.StartsWith("Upload", StringComparison.OrdinalIgnoreCase)) up = v;
            }
            nics.Add(new NicRates(hw.Identifier.ToString(), hw.Name, down, up));
        }

        var pick = NetworkSelector.Select(nics, NetworkSelector.ActiveInterfaceIds(), _map.NetworkAdapter, _nicId);
        if (pick?.Id != _nicId && pick is not null) Log.Info($"NETWORK row follows adapter \"{pick.Name}\".");
        _nicId = pick?.Id;
        return pick is null ? (null, null) : (pick.DownBps ?? 0, pick.UpBps ?? 0);
    }

    public void Dispose()
    {
        _cts.Cancel();
        try { _loop?.Wait(TimeSpan.FromSeconds(3)); }
        catch (AggregateException) { }
    }
}
