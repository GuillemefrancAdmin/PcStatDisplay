using LibreHardwareMonitor.Hardware;
using PcStatDisplay.Models;

namespace PcStatDisplay.Services;

/// <summary>
/// Owns the LibreHardwareMonitor <see cref="Computer"/> and, on its own background loop (1 s PeriodicTimer), updates
/// the hardware and builds one <see cref="PanelSnapshot"/> per tick from the sensors.json mapping. All LHM access stays
/// on that loop; the UI only ever sees immutable snapshots.
/// </summary>
public sealed class SensorService : IDisposable
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    static readonly TimeSpan LookupRefresh = TimeSpan.FromSeconds(30);   // NICs and drives can come and go

    readonly SensorMap _map;
    readonly CancellationTokenSource _cts = new();
    readonly Computer _computer = new()
    {
        // Only the hardware the panel reads: keeps the 1 s poll cheap.
        IsCpuEnabled = true,
        IsGpuEnabled = true,
        IsMotherboardEnabled = true,
        IsMemoryEnabled = true,
        IsStorageEnabled = true,
        IsNetworkEnabled = true,
    };
    Dictionary<string, ISensor> _lookup = [];
    DateTime _lookupBuilt = DateTime.MinValue;
    string? _nicId;
    AsusEc? _ec;
    IReadOnlyDictionary<string, double?> _ecValues = new Dictionary<string, double?>();
    int _errors;
    Task? _loop;

    public SensorService(SensorMap map) => _map = map;

    /// <summary>Raised on the polling thread once per tick.</summary>
    public event Action<PanelSnapshot>? SnapshotReady;

    public void Start() => _loop ??= Task.Factory.StartNew(() => RunAsync(_cts.Token), TaskCreationOptions.LongRunning).Unwrap();

    async Task RunAsync(CancellationToken ct)
    {
        try
        {
            _computer.Open();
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
            _computer.Close();
        }
    }

    /// <summary>Updates every enabled hardware item and builds a snapshot. Call only from the polling loop.</summary>
    public PanelSnapshot Poll()
    {
        foreach (var hw in _computer.Hardware) Update(hw);
        if (DateTime.UtcNow - _lookupBuilt > LookupRefresh) RebuildLookup();
        if (_ec is not null) _ecValues = _ec.Read();

        var c = DriveStats.Read(@"C:\");
        var d = DriveStats.Read(@"D:\");
        var (down, up) = NetworkRates();

        return new PanelSnapshot
        {
            CpuLoad = Read("cpu.load"),
            CpuTemp = Read("cpu.temp"),
            CpuTctl = Read("cpu.tctl"),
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
        FanRpm: Read($"gpu{n}.fan"));

    static void Update(IHardware hw)
    {
        hw.Update();
        foreach (var sub in hw.SubHardware) Update(sub);
    }

    void RebuildLookup()
    {
        var lookup = new Dictionary<string, ISensor>(StringComparer.Ordinal);
        foreach (var hw in _computer.Hardware) Collect(hw, lookup);
        _lookup = lookup;
        _lookupBuilt = DateTime.UtcNow;

        // The ASUS EC is only read when this is the board it is known for and sensors.json asks for one of its values.
        string? board = _computer.Hardware.FirstOrDefault(h => h.HardwareType == HardwareType.Motherboard)?.Name;
        bool ecMapped = _map.Tiles.Values.Any(id => id.StartsWith(AsusEc.Prefix, StringComparison.Ordinal));
        if (_ec is null && ecMapped && AsusEc.Supports(board))
        {
            _ec = new AsusEc();
            Log.Info($"Reading the ASUS embedded controller of \"{board}\".");
        }

        foreach (var (tile, id) in _map.Tiles)
            if (!(_ec is not null && IsEcSensor(id)) && !lookup.ContainsKey(id) && _logged.Add(tile))
                Log.Warn($"sensors.json: \"{tile}\" -> \"{id}\" matches no sensor on this system; the tile shows \"--\".");
    }

    readonly HashSet<string> _logged = [];

    static bool IsEcSensor(string id) => AsusEc.Sensors.Any(s => s.Id == id);

    static void Collect(IHardware hw, Dictionary<string, ISensor> lookup)
    {
        foreach (var s in hw.Sensors) lookup[s.Identifier.ToString()] = s;
        foreach (var sub in hw.SubHardware) Collect(sub, lookup);
    }

    /// <summary>
    /// A tile's reading in panel units: Data (GB) → MB, Throughput (B/s) → MB/s; others as LHM reports them.
    /// "/asus-ec/..." identifiers come from <see cref="AsusEc"/> (°C and RPM).
    /// </summary>
    double? Read(string tile)
    {
        if (_map[tile] is not { } id) return null;
        if (id.StartsWith(AsusEc.Prefix, StringComparison.Ordinal)) return _ecValues.GetValueOrDefault(id);
        if (!_lookup.TryGetValue(id, out var sensor)) return null;
        if (sensor.Value is not { } raw || !float.IsFinite(raw)) return null;
        return sensor.SensorType switch
        {
            SensorType.Data => raw * 1024.0,
            SensorType.Throughput => raw / (1024.0 * 1024.0),
            _ => raw,
        };
    }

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
