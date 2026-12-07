using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using PcStatDisplay.Layout;
using PcStatDisplay.Services;

namespace PcStatDisplay.Hosting;

/// <summary>A monitor the panel was assigned to: its device name, and its bounds when it was chosen.</summary>
public sealed record SavedMonitor(string Device, int X, int Y, int Width, int Height);

/// <summary>A monitor's Windows orientation (DMDO_* 0–3), by hardware path; the GDI name is only for the log.</summary>
public sealed record SavedOrientation(string MonitorPath, string Device, int Orientation);

/// <summary>
/// A layout the user saved in one of the slots of Canvas ▸ My layouts: its cards and separators, on the cells of
/// <see cref="CellSize"/> (<see cref="CellSizes.Key"/>), and when it was saved.
/// </summary>
public sealed record SavedLayout(CardGrid Grid, string CellSize, DateTime Saved,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Name = null)
{
    /// <summary>The layout on its cell size, made usable like a loaded grid: unknown or overlapping cards dropped (reported).</summary>
    public CardGrid ToGrid(Action<string>? warn = null)
    {
        var size = CellSizes.TryParse(CellSize, out var s) ? s : Layout.CellSize.Medium;
        var g = CanvasGeometry.For(size).Grid;
        return (Grid with { CellSize = size, Columns = g.Columns, Rows = g.Rows }).Normalise(CardCatalog.IsKnown, warn).WithBounds(g, warn);
    }

    static readonly JsonSerializerOptions FileJson = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <summary>Writes the layout to a file (Canvas ▸ My layouts ▸ Export); false (logged) if it can't be written.</summary>
    public bool SaveTo(string path)
    {
        try
        {
            File.WriteAllText(path, JsonSerializer.Serialize(this, FileJson));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Couldn't export the layout to {path}: {ex.Message}");
            return false;
        }
    }

    /// <summary>A layout read from a file (Canvas ▸ My layouts ▸ Import); null (logged) if it can't be read.</summary>
    public static SavedLayout? LoadFrom(string path)
    {
        try
        {
            var layout = JsonSerializer.Deserialize<SavedLayout>(File.ReadAllText(path), FileJson);
            if (layout?.Grid?.Cards is not null) return layout;
            Log.Warn($"{path} holds no layout.");
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Warn($"Couldn't import the layout from {path}: {ex.Message}");
        }
        return null;
    }
}

/// <summary>
/// A custom overview the user saved (Canvas ▸ Create overview from zone): its name, the cells it was made on
/// (<see cref="CellSizes.Key"/>), its size in cells, its cards at cells relative to its top-left corner (content,
/// readings, labels and styles), and when it was saved. Placed on the canvas as an independent zone overview card.
/// </summary>
public sealed record SavedOverview(string Name, string CellSize, int W, int H, IReadOnlyList<GridCard> Cards, DateTime Saved)
{
    /// <summary>The cell size it was made on (Medium if unknown).</summary>
    [JsonIgnore]
    public CellSize Cells => CellSizes.TryParse(CellSize, out var s) ? s : Layout.CellSize.Medium;

    /// <summary>A zone overview card holding a copy of the cards, at the top-left cell.</summary>
    public GridCard ToCard() => new(CardCatalog.ZoneId, 0, 0, W, H, Inner: Cards.ToList()) { Name = Name, CellSize = Cells };

    /// <summary>The definition of zone card <paramref name="zone"/>, made on <paramref name="size"/> cells, named <paramref name="name"/>.</summary>
    public static SavedOverview From(GridCard zone, CellSize size, string name, DateTime saved) =>
        new(name, size.Key(), zone.W, zone.H, zone.Inner?.ToList() ?? [], saved);
}

/// <summary>Top-left corner of a dragged panel, in physical pixels.</summary>
public sealed record SavedPoint(int X, int Y);

/// <summary>
/// The panel's per-user layout (%LocalAppData%\PcStatDisplay\panel-settings.json): lock, assigned monitor, dragged
/// position and portrait turn direction, saved on every change, and the card grid, saved when the panel is locked. Missing or unreadable files give the defaults (unlocked, automatic placement);
/// saving goes through a temp file flushed to disk, so a panel crash, PC crash or power cut leaves the old or the new
/// settings, never half a file. Delete the file to reset the layout.
/// </summary>
/// <param name="PortraitTurnLeft">Turn the picture counter-clockwise (not clockwise) on a portrait monitor.</param>
/// <param name="Orientations">Windows orientation remembered per monitor, re-applied at start (<see cref="OrientationMemory"/>).</param>
/// <param name="Grid">The card grid as of the last lock (null: the blank canvas). Saved only when the panel is locked.</param>
/// <param name="Bars">The bars as of the last lock (null: no bars). Saved only when the panel is locked.</param>
/// <param name="CellSize">The grid's cell size as of the last lock (<see cref="CellSizes.Key"/>: extraSmall, small, medium,
/// large, extraLarge); the grid's cards are in its cells. Null (files saved before cell sizes) or unknown: Medium.</param>
/// <param name="Fahrenheit">Show temperatures in °F (saved at once, like the other display settings).</param>
/// <param name="HidePeaks">Don't draw the peak markers on gauges and bars (saved at once).</param>
/// <param name="Clock24h">Show the clock in 24-hour format (saved at once).</param>
/// <param name="Margin">The margin around the grid as of the last lock, in px on all four sides (null or not one of
/// <see cref="CanvasGeometry.MarginChoices"/>: the default 10 × 6 px); the grid's cards are on the cells it leaves.</param>
/// <param name="NetMegabits">Show network speeds in Mbit/s rather than KB/s (saved at once).</param>
/// <param name="Brightness">The panel's brightness in % (100, 75, 50 or 25; anything else counts as 100); saved at once.</param>
/// <param name="HideOutlines">Don't draw the dashed edit outlines while unlocked (around head stats and free cells); saved at once.</param>
/// <param name="Layouts">The user's saved layouts, one per slot of Canvas ▸ My layouts (null: empty slot); saved at once.</param>
/// <param name="Overviews">The user's custom overviews (Canvas ▸ Create overview from zone, My overviews), in the order
/// they were saved; null: none. Saved at once.</param>
public sealed record PanelSettings(bool Locked = false, SavedMonitor? Monitor = null, SavedPoint? Position = null,
    bool PortraitTurnLeft = false, IReadOnlyList<SavedOrientation>? Orientations = null, CardGrid? Grid = null, PanelBars? Bars = null,
    string? CellSize = null, bool Fahrenheit = false, bool HidePeaks = false, bool Clock24h = false,
    IReadOnlyList<SavedLayout?>? Layouts = null, int Brightness = 100, bool NetMegabits = false, int? Margin = null,
    bool HideOutlines = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<SavedOverview>? Overviews = null)
{
    // --- custom overviews ---

    /// <summary>Why <paramref name="name"/> can't name a custom overview (empty, or another one's name, case ignored,
    /// <paramref name="except"/> aside), or null when it can.</summary>
    public string? OverviewNameError(string? name, string? except = null)
    {
        string n = name?.Trim() ?? "";
        if (n.Length == 0) return "Enter a name.";
        return (Overviews ?? []).Any(o => string.Equals(o.Name, n, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(o.Name, except, StringComparison.OrdinalIgnoreCase))
            ? $"An overview named \"{n}\" already exists." : null;
    }

    /// <summary>The name suggested for a new custom overview: "Overview N", the first number not used yet.</summary>
    public string NextOverviewName()
    {
        for (int n = 1; ; n++)
            if (OverviewNameError($"Overview {n}") is null) return $"Overview {n}";
    }

    /// <summary>The custom overview named <paramref name="name"/> (case ignored), or null.</summary>
    public SavedOverview? OverviewNamed(string name) =>
        (Overviews ?? []).FirstOrDefault(o => string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The settings with <paramref name="overview"/> added (its name trimmed); null if the name is refused.</summary>
    public PanelSettings? WithOverview(SavedOverview overview) =>
        OverviewNameError(overview.Name) is null
            ? this with { Overviews = [.. Overviews ?? [], overview with { Name = overview.Name.Trim() }] } : null;

    /// <summary>The settings with custom overview <paramref name="name"/> renamed; null if it doesn't exist or the new name is refused.</summary>
    public PanelSettings? RenameOverview(string name, string newName) =>
        OverviewNamed(name) is { } o && OverviewNameError(newName, except: o.Name) is null
            ? this with { Overviews = Overviews!.Select(x => ReferenceEquals(x, o) ? x with { Name = newName.Trim() } : x).ToList() } : null;

    /// <summary>The settings without custom overview <paramref name="name"/> (unchanged if there is none).</summary>
    public PanelSettings DeleteOverview(string name) =>
        OverviewNamed(name) is { } o
            ? this with { Overviews = Overviews!.Count == 1 ? null : Overviews.Where(x => !ReferenceEquals(x, o)).ToList() } : this;

    /// <summary>The saved cell size: Medium when none is saved or the value is unknown (logged at load).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public CellSize Cells => CellSizes.TryParse(CellSize, out var size) ? size : Layout.CellSize.Medium;

    public static readonly PanelSettings Default = new();

    /// <summary>The brightness levels offered in Canvas ▸ Brightness, in %.</summary>
    public static readonly IReadOnlyList<int> BrightnessLevels = [100, 75, 50, 25];

    /// <summary>The saved brightness as a fraction (1 when it isn't one of <see cref="BrightnessLevels"/>).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public double BrightnessFraction => BrightnessLevels.Contains(Brightness) ? Brightness / 100.0 : 1;

    /// <summary>The number of slots in Canvas ▸ My layouts.</summary>
    public const int LayoutSlots = 3;

    /// <summary>The layout in slot <paramref name="slot"/> (0-based), or null.</summary>
    public SavedLayout? LayoutAt(int slot) => Layouts is { } l && slot >= 0 && slot < l.Count ? l[slot] : null;

    /// <summary>The settings with <paramref name="layout"/> in slot <paramref name="slot"/> (null: cleared).</summary>
    public PanelSettings WithLayout(int slot, SavedLayout? layout)
    {
        var list = (Layouts ?? []).ToList();
        while (list.Count < LayoutSlots) list.Add(null);
        list[slot] = layout;
        return this with { Layouts = list.All(x => x is null) ? null : list };
    }

    /// <summary>The grid's cell version, always written: 2 = small cells (≈ 64 px). A file with a grid but no version
    /// was saved on the former 9 × 3 cells.</summary>
    public int GridVersion => 2;

    /// <summary>True when the loaded grid was saved on the former 9 × 3 cells and must be converted.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool CoarseGrid { get; init; }

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PcStatDisplay", "panel-settings.json");

    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static PanelSettings Load(string path)
    {
        if (!File.Exists(path)) return Default;
        try
        {
            string text = File.ReadAllText(path);
            var settings = JsonSerializer.Deserialize<PanelSettings>(text, Json) ?? Default;
            // The previous version saved a preset "layout" (main cards and placeholders); it isn't converted. It stays
            // in the file until the next save, which drops it.
            if (settings.Grid is null && JsonDocument.Parse(text).RootElement is { ValueKind: JsonValueKind.Object } root
                && root.TryGetProperty("layout", out _))
                Log.Info("The card layout saved by the previous version (presets and placeholders) isn't converted; starting from the blank canvas.");
            if (settings.Grid is not null && JsonDocument.Parse(text).RootElement is { ValueKind: JsonValueKind.Object } r
                && !r.TryGetProperty("gridVersion", out _))
                settings = settings with { CoarseGrid = true };
            if (settings.CellSize is { } cells && !CellSizes.TryParse(cells, out _))
                Log.Warn($"Unknown cell size \"{cells}\" in {path}; using Medium.");
            return settings;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            Log.Warn($"{path} can't be read ({ex.Message}); using the default layout.");
            return Default;
        }
    }

    public void Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + ".tmp";
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, this, Json);
                // Past the Windows write cache: after a crash or power cut the rename below must never point at an
                // empty or half-written file.
                file.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Couldn't save {path}: {ex.Message}");
        }
    }
}
