using System.Windows.Media;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Layout;

/// <summary>What kind of content a card shows (decides how its variants are drawn).</summary>
public enum CardKind { Cpu, Gpu1, Gpu2, Group, Reading, Separator, DriveOverview, Text, Zone }

/// <summary>
/// A way of drawing a content, used when the card is at least <see cref="MinW"/>×<see cref="MinH"/> Medium cells, or —
/// when <see cref="PxW"/> is set — on Extra small cells, at least <see cref="PxW"/>×<see cref="PxH"/> px counted in
/// those cells (so a small design gets the fewest small cells it needs: a temperature on 3×1 Extra small cells).
/// </summary>
public sealed record CardVariant(string Name, int MinW, int MinH, double PxW = 0, double PxH = 0)
{
    /// <summary>The pixel size the variant is drawn at (and only ever scaled up from).</summary>
    public (double W, double H) Design => PxW > 0 ? (PxW, PxH) : (GridGeometry.Standard.SpanW(MinW), GridGeometry.Standard.SpanH(MinH));
}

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
    /// <remarks>A pixel-sized variant counts its own cells only on Extra small cells (the smaller sizes it was made for);
    /// on the other sizes it takes its Medium minimum like the rest, so their smallest cards don't change.</remarks>
    public static (int W, int H) MinCells(CardVariant v, CellSize size) =>
        v.PxW > 0 && size == CellSize.ExtraSmall ? CellScale.CellsFor(size, v.PxW, v.PxH) : CellScale.Cells(size, v.MinW, v.MinH);

    /// <summary>True if some variant fits a <paramref name="w"/>×<paramref name="h"/> card on <paramref name="size"/> cells.</summary>
    public bool Fits(int w, int h, CellSize size) => Variants.Any(v => MinCells(v, size) is var m && m.W <= w && m.H <= h);

    /// <summary>The smallest width and the smallest height any variant needs (not always one size: 3×1 and 2×2).</summary>
    public (int W, int H) MinSize(CellSize size) =>
        (Variants.Min(v => MinCells(v, size).W), Variants.Min(v => MinCells(v, size).H));

    /// <summary>The smallest size at least <paramref name="w"/>×<paramref name="h"/> that a variant fits (grown as little as possible).</summary>
    public (int W, int H) GrowToFit(int w, int h, CellSize size) => Fits(w, h, size) ? (w, h)
        : Variants.Select(v => MinCells(v, size)).Select(m => (W: Math.Max(w, m.W), H: Math.Max(h, m.H)))
            .OrderBy(s => s.W * s.H).ThenBy(s => s.H).First();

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
    /// <summary>The text card's content id.</summary>
    public const string TextCardId = "text";
    /// <summary>The separators' group (not one of <see cref="Groups"/>: separators aren't in the card catalogue menus).</summary>
    public const string SeparatorGroup = "Separators";
    /// <summary>
    /// The zone overview card's content id: the user's own overview, a group of whole cards kept in its
    /// <see cref="GridCard.Inner"/> (zone-relative cells) and named by <see cref="GridCard.Name"/>. Not in the catalogue
    /// menus: zone cards are made with Create overview from zone and placed from My overviews.
    /// </summary>
    public const string ZoneId = "zone";
    /// <summary>The zone card's group (not one of <see cref="Groups"/>).</summary>
    public const string ZoneGroup = "My overviews";

    /// <summary>
    /// Every reading — and the CPU and GPU overviews, by their load — also comes smaller than a line: "strip", name and
    /// value on one line ("Tctl 105°C", 3×1 Extra small cells), and "mini", name over value (2×2 Extra small cells). A
    /// name too long for them ("MP700 PRO") is hidden: the card shows the value alone, the name in its tooltip; a unit
    /// that doesn't fit beside the value is dropped.
    /// </summary>
    static readonly CardVariant[] Small =
        [new("strip", 2, 1, StripWidth, Controls.BarItem.TightHeight), new("mini", 2, 1, MiniWidth, Controls.StatTile.CompactHeight)];

    /// <summary>
    /// Overview variants (in ≈ 64 px cells): load on one line (2×1), load tile (2×2), load and temperature (4×2), gauge
    /// with two stats (4×3), full head (6×4).
    /// </summary>
    static readonly CardVariant[] Overview =
        [.. Small, new("line", 2, 1), new("load", 2, 2), new("load+temp", 4, 2), new("gauge", 4, 3), new("head", 6, 4)];
    /// <summary>A reading: one line (2×1) or the tile (2×2); percentages also get a gauge (4×3).</summary>
    static readonly CardVariant[] Reading = [.. Small, new("line", 2, 1), new("tile", 2, 2)];
    static readonly CardVariant[] ReadingOrGauge = [.. Small, new("line", 2, 1), new("tile", 2, 2), new("gauge", 4, 3)];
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
            new("overview.fans", OverviewGroup, "Fans", CardKind.Group, SensorCatalog.Neutral, (8, 4), Blocks,
                ["fan.aio", "fan.cpu", "fan.cpuopt", "fan.chassis3", "fan.chassis5", "gpu1.fan", "gpu2.fan"]),
            new("overview.storage", OverviewGroup, "Storage", CardKind.Group, SensorCatalog.Neutral, (8, 4), Blocks,
                ["drive1.used", "drive1.temp", "drive1.read", "drive1.write", "drive2.used", "drive2.temp", "drive2.read", "drive2.write"]),
            new("overview.drives", OverviewGroup, "Drive overview (3×7)", CardKind.DriveOverview, SensorCatalog.Neutral, (3, 7), Blocks),
            new("overview.network", OverviewGroup, "Network", CardKind.Group, Palette.Net, (4, 2), Blocks, ["net.down", "net.up"]),
        };
        // Legacy reading separators: retained for saved layouts and former bars, but new dividers are GridLine values.
        // a card showing the user's own text (Canvas ▸ Edit text)
        list.Add(new(TextCardId, OverviewGroup, "Text", CardKind.Text, Palette.Text, (4, 1),
            [new("text", 2, 1, StripWidth, Controls.BarItem.TightHeight), new("text", 2, 1, MiniWidth, Controls.StatTile.CompactHeight), new("text", 2, 1)]));
        list.Add(new(ZoneId, ZoneGroup, "Overview", CardKind.Zone, SensorCatalog.Neutral, (2, 1), [new("zone", 2, 1)]));
        list.Add(new(Separators.Horizontal, SeparatorGroup, "Horizontal separator", CardKind.Separator, Palette.Muted, (18, 1), [new("separator", 2, 1)]));
        list.Add(new(Separators.Vertical, SeparatorGroup, "Vertical separator", CardKind.Separator, Palette.Muted, (2, 5), [new("separator", 2, 2)]));
        foreach (var d in SensorCatalog.All)
            list.Add(new(d.Id, d.Group, d.Label, CardKind.Reading, d.Accent, (2, 2),
                IsPercent(d) ? ReadingOrGauge : Reading, Reading: d));
        return list;
    }

    /// <summary>
    /// The strip's and the mini's widths: about 3 and 2 Extra small cells (120.6 and 78.4 px), so they are drawn at the
    /// card's own width rather than scaled up into fewer pixels.
    /// </summary>
    const double StripWidth = 120, MiniWidth = 78;
}
