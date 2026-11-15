using System.IO;
using System.Text.Json;

namespace PcStatDisplay.Services;

/// <summary>
/// Tile ID → LibreHardwareMonitor sensor identifier, read from sensors.json next to the exe.
/// A missing or broken file never stops the app: every tile just resolves to null ("--").
/// </summary>
public sealed class SensorMap
{
    public const string FileName = "sensors.json";
    public const string NetworkAdapterKey = "network.adapter";
    /// <summary>Old panel option, now the panel's `--topmost` switch; still accepted in the file but ignored.</summary>
    public const string LegacyTopmostKey = "window.topmost";

    static readonly string[] GpuTileSuffixes =
        ["load", "temp", "temp.memory", "power", "power.limit", "vram.used", "fan"];

    /// <summary>Every tile the panel reads from LHM. Keys outside this set (and the options) are reported as unknown.</summary>
    public static readonly IReadOnlyList<string> TileIds =
    [
        "cpu.load", "cpu.temp", "cpu.tctl", "cpu.power", "board.temp", "vrm.temp",
        "fan.aio", "fan.cpu", "fan.cpuopt", "fan.chassis3", "fan.chassis5",
        .. GpuTiles(1), .. GpuTiles(2),
        "memory.used",
        "storage1.temp", "storage1.read", "storage1.write",
        "storage2.temp", "storage2.read", "storage2.write",
    ];

    static IEnumerable<string> GpuTiles(int n) => GpuTileSuffixes.Select(s => $"gpu{n}.{s}");

    readonly Dictionary<string, string> _tiles;

    SensorMap(Dictionary<string, string> tiles, string? networkAdapter)
    {
        _tiles = tiles;
        NetworkAdapter = networkAdapter;
    }

    public static SensorMap Empty { get; } = new([], null);

    /// <summary>Optional adapter name (as LHM / Windows names it) that overrides the busiest-adapter pick.</summary>
    public string? NetworkAdapter { get; }

    public IReadOnlyDictionary<string, string> Tiles => _tiles;

    /// <summary>Sensor identifier for a tile, or null when the tile is unmapped.</summary>
    public string? this[string tileId] => _tiles.GetValueOrDefault(tileId);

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

        var tiles = new Dictionary<string, string>(StringComparer.Ordinal);
        string? adapter = null;
        var known = TileIds.ToHashSet(StringComparer.Ordinal);

        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            switch (prop.Name)
            {
                case NetworkAdapterKey:
                    if (prop.Value.ValueKind == JsonValueKind.String) adapter = NullIfBlank(prop.Value.GetString());
                    else if (prop.Value.ValueKind != JsonValueKind.Null) Log.Warn($"{FileName}: \"{NetworkAdapterKey}\" must be a string or null.");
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
                        tiles[prop.Name] = id;
                    else if (prop.Value.ValueKind != JsonValueKind.Null)
                        Log.Warn($"{FileName}: \"{prop.Name}\" must be a sensor identifier string.");
                    break;
            }
        }
        return new SensorMap(tiles, adapter);
    }

    static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
