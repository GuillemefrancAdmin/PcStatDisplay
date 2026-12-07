using System.IO;
using System.Text.Json;

namespace PcStatDisplay.Services;

/// <summary>
/// Tile ID → LibreHardwareMonitor sensor identifier, read from sensors.json next to the exe. A tile may also list
/// several identifiers (a JSON array): the service then shows their average (a core's load from its two threads).
/// A missing or broken file never stops the app: every tile just resolves to null ("--").
/// </summary>
public sealed class SensorMap
{
    public const string FileName = "sensors.json";
    public const string NetworkAdapterKey = "network.adapter";
    /// <summary>false = never touch the GPU hardware, so the GPU tiles show "--" and nvml.dll is never called.</summary>
    public const string GpuEnabledKey = "gpu.enabled";
    /// <summary>false = never refresh the drive hardware, so the drive tiles show "--". Its SMART read can be slow.</summary>
    public const string StorageEnabledKey = "storage.enabled";
    /// <summary>Old panel option, now the panel's `--topmost` switch; still accepted in the file but ignored.</summary>
    public const string LegacyTopmostKey = "window.topmost";

    static readonly string[] GpuTileSuffixes =
        ["load", "temp", "temp.memory", "power", "power.limit", "vram.used", "fan", "clock"];

    /// <summary>The CPU cores with a load tile (cpu.core1.load … cpu.core16.load): the Ryzen 9 9950X3D's 16.</summary>
    public const int CoreCount = 16;

    public static string CoreTile(int n) => $"cpu.core{n}.load";

    /// <summary>Every tile the panel reads from LHM. Keys outside this set (and the options) are reported as unknown.</summary>
    public static readonly IReadOnlyList<string> TileIds =
    [
        "cpu.load", "cpu.temp", "cpu.tctl", "cpu.ccd1.temp", "cpu.ccd2.temp", "cpu.clock", "cpu.power", "board.temp", "vrm.temp",
        .. Enumerable.Range(1, CoreCount).Select(CoreTile),
        "fan.aio", "fan.cpu", "fan.cpuopt", "fan.chassis3", "fan.chassis5",
        .. GpuTiles(1), .. GpuTiles(2),
        "memory.used",
        "storage1.temp", "storage1.read", "storage1.write",
        "storage2.temp", "storage2.read", "storage2.write",
    ];

    static IEnumerable<string> GpuTiles(int n) => GpuTileSuffixes.Select(s => $"gpu{n}.{s}");

    readonly Dictionary<string, string[]> _tiles;

    SensorMap(Dictionary<string, string[]> tiles, string? networkAdapter, bool gpuEnabled = true, bool storageEnabled = true)
    {
        _tiles = tiles;
        NetworkAdapter = networkAdapter;
        GpuEnabled = gpuEnabled;
        StorageEnabled = storageEnabled;
    }

    public static SensorMap Empty { get; } = new([], null, true, true);

    /// <summary>Optional adapter name (as LHM / Windows names it) that overrides the busiest-adapter pick.</summary>
    public string? NetworkAdapter { get; }

    /// <summary>Whether the GPU hardware is read at all. False when sensors.json says so, or when the crash guard
    /// closed its latch (see <see cref="CrashGuard"/>).</summary>
    public bool GpuEnabled { get; }

    /// <summary>Whether the drive hardware is refreshed at all. False when sensors.json says so; the drive tiles
    /// then show "--" while every other tile keeps its 1 s cadence.</summary>
    public bool StorageEnabled { get; }

    /// <summary>Each mapped tile's (first) sensor identifier.</summary>
    public IReadOnlyDictionary<string, string> Tiles => _tiles.ToDictionary(t => t.Key, t => t.Value[0], StringComparer.Ordinal);

    /// <summary>Every (tile, identifier) pair: a tile listing several identifiers appears once per identifier.</summary>
    public IEnumerable<(string Tile, string Id)> AllIds => _tiles.SelectMany(t => t.Value.Select(id => (t.Key, id)));

    /// <summary>Sensor identifier for a tile (its first, if it lists several), or null when the tile is unmapped.</summary>
    public string? this[string tileId] => _tiles.TryGetValue(tileId, out var ids) ? ids[0] : null;

    /// <summary>Every sensor identifier of a tile (empty when unmapped).</summary>
    public IReadOnlyList<string> IdsOf(string tileId) => _tiles.TryGetValue(tileId, out var ids) ? ids : [];

    public static SensorMap LoadDefault() => Load(Path.Combine(AppContext.BaseDirectory, FileName));

    public static SensorMap Load(string path)
    {
        if (!File.Exists(path))
        {
            Log.Warn($"{FileName} not found at {path}; every mapped tile shows \"--\".");
            return Empty;
        }
        try
        {
            return Parse(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Log.Error($"{FileName} could not be read; every mapped tile shows \"--\"", ex);
            return Empty;
        }
    }

    public static SensorMap Parse(string json)
    {
        using var doc = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        });
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"{FileName} must contain a JSON object.");

        var tiles = new Dictionary<string, string[]>(StringComparer.Ordinal);
        string? adapter = null;
        bool gpuEnabled = true;
        bool storageEnabled = true;
        var known = TileIds.ToHashSet(StringComparer.Ordinal);

        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            switch (prop.Name)
            {
                case NetworkAdapterKey:
                    if (prop.Value.ValueKind == JsonValueKind.String) adapter = NullIfBlank(prop.Value.GetString());
                    else if (prop.Value.ValueKind != JsonValueKind.Null) Log.Warn($"{FileName}: \"{NetworkAdapterKey}\" must be a string or null.");
                    break;
                case GpuEnabledKey:
                    if (prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) gpuEnabled = prop.Value.GetBoolean();
                    else if (prop.Value.ValueKind != JsonValueKind.Null) Log.Warn($"{FileName}: \"{GpuEnabledKey}\" must be true or false.");
                    break;
                case StorageEnabledKey:
                    if (prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) storageEnabled = prop.Value.GetBoolean();
                    else if (prop.Value.ValueKind != JsonValueKind.Null) Log.Warn($"{FileName}: \"{StorageEnabledKey}\" must be true or false.");
                    break;
                case LegacyTopmostKey:
                    Log.Info($"{FileName}: \"{LegacyTopmostKey}\" is ignored; start the panel with --topmost instead.");
                    break;
                default:
                    if (prop.Name.StartsWith("//", StringComparison.Ordinal)) break;   // comment-style keys
                    if (!known.Contains(prop.Name))
                    {
                        Log.Warn($"{FileName}: unknown key \"{prop.Name}\" ignored.");
                        break;
                    }
                    if (prop.Value.ValueKind == JsonValueKind.String && NullIfBlank(prop.Value.GetString()) is { } id)
                        tiles[prop.Name] = [id];
                    else if (prop.Value.ValueKind == JsonValueKind.Array && Identifiers(prop.Value) is { Length: > 0 } ids)
                        tiles[prop.Name] = ids;
                    else if (prop.Value.ValueKind != JsonValueKind.Null)
                        Log.Warn($"{FileName}: \"{prop.Name}\" must be a sensor identifier string or a non-empty array of them.");
                    break;
            }
        }
        return new SensorMap(tiles, adapter, gpuEnabled, storageEnabled);
    }

    /// <summary>An array's identifiers, or null if any entry isn't a non-blank string.</summary>
    static string[]? Identifiers(JsonElement array)
    {
        var ids = new List<string>();
        foreach (var e in array.EnumerateArray())
        {
            if (e.ValueKind != JsonValueKind.String || NullIfBlank(e.GetString()) is not { } id) return null;
            ids.Add(id);
        }
        return [.. ids];
    }

    static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
