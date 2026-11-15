using System.Windows.Media;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Layout;

/// <summary>What kind of content a card shows (decides how its variants are drawn).</summary>
public enum CardKind { Cpu, Gpu1, Gpu2, Group, Reading, Separator, DriveOverview }

/// <summary>A way of drawing a content, used when the card is at least <see cref="MinW"/>×<see cref="MinH"/> cells.</summary>
public sealed record CardVariant(string Name, int MinW, int MinH);

/// <summary>
/// One thing a card can show: an overview (CPU, GPU, a group of readings) or a single reading. <see cref="Variants"/>
/// go from simplest to richest; a card shows the richest that fits its size. <see cref="DefaultSize"/> is used when the
/// content is added. For groups, <see cref="Items"/> are the readings shown one per cell.
/// </summary>
public sealed record CardContent(string Id, string Group, string Label, CardKind Kind, Color Accent, (int W, int H) DefaultSize,
    IReadOnlyList<CardVariant> Variants, IReadOnlyList<string>? Items = null, SensorDef? Reading = null)
{
    /// <summary>
    /// The richest variant that fits a W×H card on <paramref name="size"/> cells (every content has a 2×1 variant, the
    /// smallest card). Variant minimums are in Medium cells and converted with <see cref="CellScale"/>.
    /// </summary>
    public CardVariant VariantFor(int w, int h, CellSize size = CellSize.Medium) =>
        Variants.LastOrDefault(v => MinCells(v, size) is var m && m.W <= w && m.H <= h) ?? Variants[0];

    /// <summary>A variant's minimum size on <paramref name="size"/> cells.</summary>
    public static (int W, int H) MinCells(CardVariant v, CellSize size) => CellScale.Cells(size, v.MinW, v.MinH);

    /// <summary>The size the content takes when added on <paramref name="size"/> cells.</summary>
    public (int W, int H) DefaultSizeFor(CellSize size) =>
        Kind == CardKind.DriveOverview ? DefaultSize : CellScale.Cells(size, DefaultSize);
}

/// <summary>
/// Every content a card can show: the overviews (CPU, GPU 1, GPU 2, Fans, Storage, Network) and every single reading
/// of <see cref="SensorCatalog"/> (same ids, so saved cards keep working).
/// </summary>
public static class CardCatalog
{
    public const string OverviewGroup = "Overviews";
    /// <summary>The separators' group (not one of <see cref="Groups"/>: separators aren't in the card catalogue menus).</summary>
    public const string SeparatorGroup = "Separators";

    /// <summary>
    /// Overview variants (in ≈ 64 px cells): load on one line (2×1), load tile (2×2), load and temperature (4×2), gauge
    /// with two stats (4×3), full head (6×4).
    /// </summary>
    static readonly CardVariant[] Overview =
        [new("line", 2, 1), new("load", 2, 2), new("load+temp", 4, 2), new("gauge", 4, 3), new("head", 6, 4)];
    /// <summary>A reading: one line (2×1) or the tile (2×2); percentages also get a gauge (4×3).</summary>
    static readonly CardVariant[] Reading = [new("line", 2, 1), new("tile", 2, 2)];
    static readonly CardVariant[] ReadingOrGauge = [new("line", 2, 1), new("tile", 2, 2), new("gauge", 4, 3)];
    /// <summary>Groups: one item per 2×2 block (a tile) or 2×1 block (a line).</summary>
    static readonly CardVariant[] Blocks = [new("blocks", 2, 1)];

    public static readonly IReadOnlyList<CardContent> All = Build();
    static readonly Dictionary<string, CardContent> ById = All.ToDictionary(c => c.Id);

    public static CardContent? Find(string? id) => id is not null && ById.TryGetValue(id, out var c) ? c : null;
    public static bool IsKnown(string id) => ById.ContainsKey(id);

    /// <summary>Menu groups: Overviews, then the single-reading groups.</summary>
    public static IEnumerable<string> Groups => [OverviewGroup, .. SensorCatalog.Groups];

    /// <summary>A reading shown as a gauge when its card is 4×3 or bigger: percentages (loads, usage, power limit).</summary>
    public static bool IsPercent(SensorDef d) => !d.IsText && d.Unit == "%";

    static List<CardContent> Build()
    {
        var list = new List<CardContent>
        {
            new("overview.cpu", OverviewGroup, "CPU", CardKind.Cpu, Palette.Cpu, (6, 4), Overview),
            new("overview.gpu1", OverviewGroup, "GPU 1", CardKind.Gpu1, Palette.Gpu1, (6, 4), Overview),
            new("overview.gpu2", OverviewGroup, "GPU 2", CardKind.Gpu2, Palette.Gpu2, (6, 4), Overview),
            new("overview.fans", OverviewGroup, "Fans", CardKind.Group, Palette.Net, (8, 4), Blocks,
                ["fan.aio", "fan.cpu", "fan.cpuopt", "fan.chassis3", "fan.chassis5", "gpu1.fan", "gpu2.fan"]),
            new("overview.storage", OverviewGroup, "Storage", CardKind.Group, Palette.Net, (8, 4), Blocks,
                ["drive1.used", "drive1.temp", "drive1.read", "drive1.write", "drive2.used", "drive2.temp", "drive2.read", "drive2.write"]),
            new("overview.drives", OverviewGroup, "Drive overview (3×7)", CardKind.DriveOverview, Palette.Net, (3, 7), Blocks),
            new("overview.network", OverviewGroup, "Network", CardKind.Group, Palette.Net, (4, 2), Blocks, ["net.down", "net.up"]),
        };
        // Legacy reading separators: retained for saved layouts and former bars, but new dividers are GridLine values.
        list.Add(new(Separators.Horizontal, SeparatorGroup, "Horizontal separator", CardKind.Separator, Palette.Muted, (18, 1), [new("separator", 2, 1)]));
        list.Add(new(Separators.Vertical, SeparatorGroup, "Vertical separator", CardKind.Separator, Palette.Muted, (2, 5), [new("separator", 2, 2)]));
        foreach (var d in SensorCatalog.All)
            list.Add(new(d.Id, d.Group, d.Label, CardKind.Reading, d.Accent, (2, 2), IsPercent(d) ? ReadingOrGauge : Reading, Reading: d));
        return list;
    }
}
