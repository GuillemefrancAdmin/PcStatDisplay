using System.Text.Json.Serialization;

namespace PcStatDisplay.Layout;

/// <summary>Where the vertical bar is.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SideBar>))]
public enum SideBar { None, Left, Right }

/// <summary>One of the panel's bars.</summary>
public enum BarKind { Header, Footer, Side }

/// <summary>
/// A reading in a bar: its first cell along the bar and how many cells it covers. Along the header and footer the cells
/// are columns (<see cref="Col"/> is a column, <see cref="W"/> a number of columns); along the vertical bar they are
/// rows (<see cref="Col"/> is a row, <see cref="W"/> a number of rows).
/// </summary>
public sealed record BarReading(string Id, int Col, int W)
{
    public int End => Col + W;
    public bool Covers(int cell) => cell >= Col && cell < End;
    public bool Overlaps(BarReading o) => Col < o.End && o.Col < End;
}

/// <summary>
/// The panel's optional bars: a header strip, a footer strip and a vertical bar (left or right), which can be combined.
/// Every bar is made of grid cells (<see cref="BarLayout"/>): the header and footer are a row of the grid's
/// columns, the vertical bar a column of its rows. Each reading (<see cref="HeaderItems"/>, <see cref="FooterItems"/>,
/// <see cref="SideItems"/>) covers whole cells along its bar, across the bar's full thickness: at least the smallest card
/// wide in a strip, at least 2 Medium rows (a tile) tall in the vertical bar. Free cells are placeholders.
/// <para><see cref="HeaderSlots"/>, <see cref="FooterSlots"/>, <see cref="SideSlots"/>: the former fixed placeholders,
/// read from older settings and used to write the presets; <see cref="Settle"/> turns them into readings at the same
/// place.</para>
/// Saved with the card grid on lock. Turning a bar off keeps its readings, so turning it back on shows them again.
/// </summary>
public sealed record PanelBars(bool Header = false, bool Footer = false, SideBar Side = SideBar.None,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string?>? HeaderSlots = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string?>? FooterSlots = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string?>? SideSlots = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<BarReading>? HeaderItems = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<BarReading>? FooterItems = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<BarReading>? SideItems = null)
{
    public static readonly PanelBars None = new();

    /// <summary>The former fixed header: uptime, network down and up, (empty), date, clock.</summary>
    public static readonly PanelBars StandardHeader = new(Header: true,
        HeaderSlots: ["sys.uptime", "net.down", "net.up", null, "sys.date", "sys.clock"]);

    /// <summary>A former strip placeholder's width, in Medium columns (6 per strip); also a new strip reading's width.</summary>
    public const int LegacySlotColumns = 3;
    static readonly BarKind[] Kinds = [BarKind.Header, BarKind.Footer, BarKind.Side];

    public bool IsOn(BarKind kind) => kind switch
    {
        BarKind.Header => Header,
        BarKind.Footer => Footer,
        _ => Side != SideBar.None,
    };

    /// <summary>The former placeholders of a bar (null = empty), from older settings and the presets.</summary>
    public IReadOnlyList<string?> SlotsOf(BarKind kind) => (kind switch
    {
        BarKind.Header => HeaderSlots,
        BarKind.Footer => FooterSlots,
        _ => SideSlots,
    }) ?? [];

    public IReadOnlyList<BarReading> ItemsOf(BarKind kind) => (kind switch
    {
        BarKind.Header => HeaderItems,
        BarKind.Footer => FooterItems,
        _ => SideItems,
    }) ?? [];

    PanelBars WithItems(BarKind kind, IReadOnlyList<BarReading> items) => kind switch
    {
        BarKind.Header => this with { HeaderItems = items },
        BarKind.Footer => this with { FooterItems = items },
        _ => this with { SideItems = items },
    };

    PanelBars WithoutSlots(BarKind kind) => kind switch
    {
        BarKind.Header => this with { HeaderSlots = null },
        BarKind.Footer => this with { FooterSlots = null },
        _ => this with { SideSlots = null },
    };

    /// <summary>The number of cells along a bar on <paramref name="size"/> cells: the strip's columns, or the vertical bar's rows.</summary>
    public int Length(BarKind kind, CellSize size) =>
        kind == BarKind.Side ? BarLayout.For(this, size).Grid.Rows : BarLayout.StripColumns(size);

    /// <summary>The fewest cells a reading covers along a bar: the smallest card's width in a strip, 2 Medium rows (a tile) in the vertical bar.</summary>
    public static int MinLength(BarKind kind, CellSize size) =>
        kind == BarKind.Side ? CellScale.Cells(size, 1, BarLayout.SideSlotRows).H : CellScale.MinCard(size).W;

    /// <summary>The cells a new reading covers: 3 Medium columns (≈ 205 px) in a strip, 2 Medium rows in the vertical bar.</summary>
    static int NewLength(BarKind kind, CellSize size) =>
        kind == BarKind.Side ? MinLength(kind, size) : CellScale.Cells(size, LegacySlotColumns, 1).W;

    /// <summary>The reading covering cell <paramref name="cell"/> of a bar, or −1.</summary>
    public int ItemAt(BarKind kind, int cell)
    {
        var items = ItemsOf(kind);
        for (int i = 0; i < items.Count; i++) if (items[i].Covers(cell)) return i;
        return -1;
    }

    public bool IsFree(BarKind kind, int cell, CellSize size) => cell >= 0 && cell < Length(kind, size) && ItemAt(kind, cell) < 0;

    /// <summary>True if <paramref name="r"/> stays in the bar, covers at least <see cref="MinLength"/> cells and overlaps no other reading (except <paramref name="ignore"/>).</summary>
    public bool ItemFits(BarKind kind, BarReading r, CellSize size, int ignore = -1) =>
        r.Col >= 0 && r.W >= MinLength(kind, size) && r.End <= Length(kind, size)
        && !ItemsOf(kind).Where((_, i) => i != ignore).Any(o => o.Overlaps(r));

    /// <summary>
    /// Adds reading <paramref name="id"/> to a bar at cell <paramref name="cell"/>: its new length if it fits there, else
    /// shorter down to the minimum, else starting further back. Unchanged if nothing fits.
    /// </summary>
    public PanelBars AddItem(BarKind kind, string id, int cell, CellSize size)
    {
        int min = MinLength(kind, size);
        for (int w = Math.Max(min, NewLength(kind, size)); w >= min; w--)
            for (int c = cell; c > cell - w; c--)
            {
                var r = new BarReading(id, c, w);
                if (ItemFits(kind, r, size)) return WithItems(kind, [.. ItemsOf(kind), r]);
            }
        return this;
    }

    /// <summary>Shows another reading in reading <paramref name="index"/> of a bar; null removes it.</summary>
    public PanelBars SetItem(BarKind kind, int index, string? id)
    {
        var items = ItemsOf(kind).ToList();
        if (index < 0 || index >= items.Count) return this;
        if (id is null) items.RemoveAt(index);
        else items[index] = items[index] with { Id = id };
        return WithItems(kind, items);
    }

    /// <summary>Gives reading <paramref name="index"/> of a bar new cells; unchanged if they don't fit.</summary>
    public PanelBars ReframeItem(BarKind kind, int index, int start, int length, CellSize size)
    {
        var items = ItemsOf(kind).ToList();
        if (index < 0 || index >= items.Count) return this;
        var r = items[index] with { Col = start, W = length };
        if (!ItemFits(kind, r, size, index)) return this;
        items[index] = r;
        return WithItems(kind, items);
    }

    /// <summary>
    /// The bars as readings on <paramref name="size"/> cells. The former placeholders become readings at the same place:
    /// in a strip, 3 Medium columns each (6 per strip), converted to <paramref name="size"/>; in the vertical bar, one
    /// per run of rows of <see cref="BarLayout.Slots"/>. Then every reading is fitted to its bar
    /// (<see cref="Fit"/>). Each change is reported.
    /// </summary>
    public PanelBars Settle(CellSize size, Action<string>? warn = null)
    {
        var bars = this;
        foreach (var kind in Kinds)
        {
            var slots = SlotsOf(kind);
            if (slots.Count == 0) continue;
            if (bars.ItemsOf(kind).Count == 0)
            {
                List<BarReading> items;
                if (kind == BarKind.Side)
                {
                    var runs = SideRuns(bars, size);
                    items = slots.Select((id, i) => id is null || i >= runs.Count ? null : new BarReading(id, runs[i].Start, runs[i].Length))
                        .OfType<BarReading>().ToList();
                }
                else
                {
                    items = Convert(kind, slots.Select((id, i) => id is null ? null : new BarReading(id, i * LegacySlotColumns, LegacySlotColumns))
                        .OfType<BarReading>(), Pitch(BarLayout.StripGrid(CellSize.Medium).CellW), Pitch(BarLayout.StripGrid(size).CellW),
                        BarLayout.StripColumns(size), MinLength(kind, size), warn);
                }
                bars = bars.WithItems(kind, items);
            }
            bars = bars.WithoutSlots(kind);
        }
        return bars.Fit(size, warn);
    }

    /// <summary>The vertical bar's former placeholders as runs of rows (first row, number of rows).</summary>
    static List<(int Start, int Length)> SideRuns(PanelBars bars, CellSize size) =>
        SideSlotRuns(BarLayout.For(bars, size).Grid.Rows, MinLength(BarKind.Side, size)).ToList();

    /// <summary><paramref name="count"/> rows shared into as many runs of at least <paramref name="unit"/> rows as fit; leftovers go one each to the first runs.</summary>
    internal static IEnumerable<(int Start, int Length)> SideSlotRuns(int count, int unit)
    {
        int n = Math.Max(1, count / Math.Max(1, unit)), baseLen = count / n, extra = count % n, at = 0;
        for (int i = 0; i < n; i++)
        {
            int len = baseLen + (i < extra ? 1 : 0);
            yield return (at, len);
            at += len;
        }
    }

    /// <summary>
    /// Every bar's readings fitted to the bar on <paramref name="size"/> cells (after a bar turned on or off changed the
    /// vertical bar's rows): readings past the end are shortened, down to the minimum, else removed (reported).
    /// </summary>
    public PanelBars Fit(CellSize size, Action<string>? warn = null)
    {
        var bars = this;
        foreach (var kind in Kinds)
        {
            var items = ItemsOf(kind);
            if (items.Count == 0) continue;
            int count = Length(kind, size), min = MinLength(kind, size);
            var kept = new List<BarReading>();
            bool changed = false;
            foreach (var r in items)
            {
                var c = r.End > count ? r with { W = count - r.Col } : r;
                if (c.Col < 0 || c.W < min || kept.Any(k => k.Overlaps(c)))
                {
                    warn?.Invoke($"Panel bars: \"{r.Id}\" no longer fits the {Name(kind)}; removed.");
                    changed = true;
                    continue;
                }
                changed |= c != r;
                kept.Add(c);
            }
            if (changed) bars = bars.WithItems(kind, kept);
        }
        return bars;
    }

    /// <summary>Every bar's readings moved from <paramref name="from"/> to <paramref name="to"/> cells, to the nearest cells (reported).</summary>
    public PanelBars ConvertTo(CellSize from, CellSize to, Action<string>? warn = null)
    {
        if (from == to) return this;
        var bars = this;
        var f = BarLayout.For(this, from);
        var t = BarLayout.For(this, to);
        foreach (var kind in Kinds)
        {
            if (ItemsOf(kind).Count == 0) continue;
            var (fp, tp) = kind == BarKind.Side
                ? (Pitch(f.Grid.CellH), Pitch(t.Grid.CellH))
                : (Pitch(f.Surface.CellW), Pitch(t.Surface.CellW));
            bars = bars.WithItems(kind, Convert(kind, ItemsOf(kind), fp, tp, Length(kind, to), MinLength(kind, to), warn));
        }
        return bars;
    }

    static double Pitch(double cell) => cell + GridGeometry.Gap;

    static string Name(BarKind kind) => kind == BarKind.Side ? "vertical bar" : kind.ToString().ToLowerInvariant();

    /// <summary>Readings moved from cells of pitch <paramref name="fp"/> to the nearest cells of pitch <paramref name="tp"/>; overlaps dropped.</summary>
    static List<BarReading> Convert(BarKind kind, IEnumerable<BarReading> items, double fp, double tp, int count, int min, Action<string>? warn)
    {
        var kept = new List<BarReading>();
        foreach (var r in items)
        {
            int a = (int)Math.Round(r.Col * fp / tp, MidpointRounding.AwayFromZero);
            int b = Math.Max((int)Math.Round(r.End * fp / tp, MidpointRounding.AwayFromZero), a + min);
            if (b > count) (a, b) = (Math.Max(0, Math.Min(a, count - min)), count);
            var c = r with { Col = a, W = b - a };
            if (c.W < min || kept.Any(k => k.Overlaps(c)))
            {
                warn?.Invoke($"Panel bars: \"{r.Id}\" no longer fits the {Name(kind)}; removed.");
                continue;
            }
            kept.Add(c);
        }
        return kept;
    }

    /// <summary>
    /// Unknown readings become empty placeholders (former placeholders) or are removed (readings), and readings outside
    /// their bar or overlapping an earlier one are removed; each is reported through <paramref name="warn"/>.
    /// </summary>
    public PanelBars Normalise(Func<string, bool> isKnown, Action<string>? warn = null, CellSize size = CellSize.Medium)
    {
        IReadOnlyList<string?>? Clean(IReadOnlyList<string?>? slots, string bar)
        {
            if (slots is null) return null;
            var list = slots.ToList();
            for (int i = 0; i < list.Count; i++)
                if (list[i] is { } id && !isKnown(id))
                {
                    warn?.Invoke($"Panel bars: unknown reading \"{id}\" in {bar} placeholder {i + 1}; left empty.");
                    list[i] = null;
                }
            return list;
        }
        IReadOnlyList<BarReading>? CleanItems(BarKind kind, IReadOnlyList<BarReading>? items)
        {
            if (items is null) return null;
            var kept = new List<BarReading>();
            int count = Length(kind, size), min = MinLength(kind, size);
            foreach (var r in items)
            {
                if (r?.Id is null || !isKnown(r.Id)) warn?.Invoke($"Panel bars: unknown reading \"{r?.Id}\" in the {Name(kind)}; removed.");
                else if (r.Col < 0 || r.W < min || r.End > count || kept.Any(k => k.Overlaps(r)))
                    warn?.Invoke($"Panel bars: \"{r.Id}\" in the {Name(kind)} (cells {r.Col + 1}–{r.End}) doesn't fit; removed.");
                else kept.Add(r);
            }
            return kept;
        }
        var bars = this with
        {
            Side = Enum.IsDefined(Side) ? Side : SideBar.None,
            HeaderSlots = Clean(HeaderSlots, "header"),
            FooterSlots = Clean(FooterSlots, "footer"),
            SideSlots = Clean(SideSlots, "vertical bar"),
        };
        return bars with
        {
            HeaderItems = bars.CleanItemsOf(BarKind.Header, CleanItems),
            FooterItems = bars.CleanItemsOf(BarKind.Footer, CleanItems),
            SideItems = bars.CleanItemsOf(BarKind.Side, CleanItems),
        };
    }

    IReadOnlyList<BarReading>? CleanItemsOf(BarKind kind, Func<BarKind, IReadOnlyList<BarReading>?, IReadOnlyList<BarReading>?> clean) =>
        clean(kind, kind switch { BarKind.Header => HeaderItems, BarKind.Footer => FooterItems, _ => SideItems });
}
