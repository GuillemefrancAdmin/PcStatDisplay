using System.Text.Json.Serialization;

namespace PcStatDisplay.Layout;

/// <summary>
/// A card on the grid: what it shows, its top-left cell and its size in cells.
/// <list type="bullet">
/// <item><see cref="Inner"/>: the readings placed in the free area of a CPU / GPU overview card (the cells outside its
/// head), each a small card with its own cell rectangle relative to the card (at least 2×1), like cards on the canvas.</item>
/// <item><see cref="Head"/>: the readings chosen for the stats in the head of an overview card (see
/// <see cref="HeadStats"/>; null = the default reading); cleared when the content changes.</item>
/// <item><see cref="Slots"/>: the former fixed placeholder blocks (2×2 / 2×1), read from older settings only and turned
/// into <see cref="Inner"/> by <see cref="ConvertSlots"/>.</item>
/// </list>
/// A legacy reading separator (<see cref="Separators"/>) is a card too: its <see cref="Inner"/> readings each cover
/// whole cells along it and its full thickness. Empty legacy separators are converted to <see cref="GridLine"/> values.
/// </summary>
public sealed record GridCard(string Content, int Col, int Row, int W, int H,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string?>? Slots = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<string?>? Head = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<GridCard>? Inner = null)
{
    /// <summary>
    /// The cell size of the grid the card is on (not saved: <see cref="CardGrid"/> sets it on its cards). Decides the
    /// head size, the variant and the smallest placed reading.
    /// </summary>
    [JsonIgnore]
    public CellSize CellSize { get; init; } = CellSize.Medium;

    /// <summary>The card's renamed labels: default text ("CPU TEMP", "Tctl"…) → the text shown (Canvas ▸ Rename labels).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string>? Labels { get; init; }

    /// <summary>How the card draws its gauges, readings placed in it included (Gauge style); null: the default (rings for gauges, a bar in a reading tile).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GaugeShape? Gauge { get; init; }

    /// <summary>True: memory readings on the card (RAM, VRAM, readings placed in it included) show the total too ("11.6 / 64 GB").</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ShowTotal { get; init; }

    /// <summary>True: the card's readings show their maximum too ("62 / 95°C"; readings placed in it included).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ShowMax { get; init; }

    /// <summary>A single reading card's own maximum, in the reading's unit (Set maximum); null: the rated one.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Max { get; init; }

    /// <summary>A text card's text (Canvas ▸ Edit text); null: empty.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; init; }

    /// <summary>A plain card: no background, border or colour tint, its content straight on the panel; a plain separator: no colour line (Canvas ▸ Plain).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Plain { get; init; }

    /// <summary>The cells taken by the head of an overview card (its variant's minimum size, top-left); null for other contents.</summary>
    [JsonIgnore]
    public (int W, int H)? HeadSize => CardCatalog.Find(Content) is { Kind: CardKind.Cpu or CardKind.Gpu1 or CardKind.Gpu2 } c
        && CardContent.MinCells(c.VariantFor(W, H, CellSize), CellSize) is var v
            ? (Math.Min(GaugeOnly ? Math.Min(v.W, v.H) : v.W, W), Math.Min(v.H, H)) : null;

    /// <summary>
    /// True for a CPU / GPU card whose head shows a gauge with stats beside it, every one of them emptied: the head is then
    /// only the gauge (as many columns as rows), and the stats' columns become free cells like the rest of the card.
    /// </summary>
    [JsonIgnore]
    public bool GaugeOnly => CardCatalog.Find(Content) is { Kind: CardKind.Cpu or CardKind.Gpu1 or CardKind.Gpu2 } c
        && ShownHeadStats(c.Kind, c.VariantFor(W, H, CellSize).Name) is { Length: > 0 } shown
        && shown.All(s => HeadAt(s) == HeadStats.Cleared);

    /// <summary>The head stats a variant shows: the gauge variant 0 and 1 (CPU) or 0 and 2 (GPU), the full head all of them.</summary>
    public static int[] ShownHeadStats(CardKind kind, string variant) => (variant, kind) switch
    {
        ("gauge", CardKind.Cpu) => [0, 1],
        ("gauge", _) => [0, 2],
        ("head", CardKind.Cpu) => [0, 1, 2],
        ("head", _) => [0, 1, 2, 3, 4],
        _ => [],
    };

    /// <summary>True for an overview card bigger than its head: the cells outside the head hold placed readings.</summary>
    [JsonIgnore]
    public bool HasInnerArea => HeadSize is { } h && (h.W < W || h.H < H);

    /// <summary>True for a separator (<see cref="Separators"/>).</summary>
    [JsonIgnore]
    public bool IsSeparator => Separators.Is(Content);

    /// <summary>True for a horizontal separator (its readings run along its columns).</summary>
    [JsonIgnore]
    public bool IsHorizontal => Content == Separators.Horizontal;

    bool InHead(int col, int row) => HeadSize is { } h && col < h.W && row < h.H;

    /// <summary>
    /// True if inner cell (col, row) is in the free area (or in a separator that can hold readings) and no placed reading
    /// covers it. A vertical separator narrower than the smallest card is a plain line: it holds no readings.
    /// </summary>
    public bool InnerFree(int col, int row) => (HasInnerArea || IsSeparator && Separators.HoldsReadings(this)) && col >= 0 && row >= 0 && col < W && row < H
        && !InHead(col, row) && !(Inner ?? []).Any(c => c.Covers(col, row));

    /// <summary>
    /// True if a placed reading at <paramref name="c"/> (card-relative) fits: inside the card, outside the head, at least
    /// the smallest card, over no other placed reading (except the one at <paramref name="ignore"/>). In a separator: the
    /// full thickness, and at least <see cref="Separators.MinLength"/> cells along it.
    /// </summary>
    public bool InnerFits(GridCard c, int ignore = -1)
    {
        if (c.Col < 0 || c.Row < 0 || c.Col + c.W > W || c.Row + c.H > H || (Inner ?? []).Where((_, i) => i != ignore).Any(o => o.Overlaps(c)))
            return false;
        if (IsSeparator)
        {
            int min = Separators.MinLength(IsHorizontal, CellSize);
            return Separators.HoldsReadings(this)
                && (IsHorizontal ? c.Row == 0 && c.H == H && c.W >= min : c.Col == 0 && c.W == W && c.H >= min);
        }
        return HeadSize is { } h && CellScale.MinCard(CellSize) is var m && c.W >= m.W && c.H >= m.H
            && !new GridCard("", 0, 0, h.W, h.H).Overlaps(c);
    }

    /// <summary>
    /// The card with only the placed readings that still fit (after a resize or a content change), in order. In a
    /// separator, readings first take its full thickness and are cut at its end.
    /// </summary>
    public GridCard FitInner()
    {
        if (Inner is null) return this;
        var kept = new List<GridCard>();
        foreach (var raw in Inner)
        {
            var c = !IsSeparator ? raw
                : IsHorizontal ? raw with { Row = 0, H = H, W = Math.Min(raw.W, W - raw.Col) }
                : raw with { Col = 0, W = W, H = Math.Min(raw.H, H - raw.Row) };
            if ((this with { Inner = kept }).InnerFits(c)) kept.Add(c);
        }
        return this with { Inner = kept.Count > 0 ? kept : null };
    }

    /// <summary>
    /// A separator with the readings <paramref name="ids"/> it doesn't show yet placed in its free cells, in order, each at
    /// the first free cell where it fits (its new length, or shorter down to the minimum), until no more fit.
    /// </summary>
    public GridCard FillReadings(IEnumerable<string> ids)
    {
        if (!IsSeparator) return this;
        var card = this;
        foreach (var id in ids)
        {
            if ((card.Inner ?? []).Any(r => r.Content == id)) continue;
            GridCard? next = null;
            for (int j = 0; j < H && next is null; j++)
                for (int i = 0; i < W && next is null; i++)
                    if (card.InnerFree(i, j)) next = card.AddReading(id, i, j) is { } placed && placed.Inner![^1] is var r
                        && (IsHorizontal ? r.Col >= i : r.Row >= j) ? placed : null;   // only forwards: keeps the order
            if (next is null) break;
            card = next;
        }
        return card;
    }

    /// <summary>
    /// A separator with reading <paramref name="id"/> placed at inner cell (col, row): its new length along the separator
    /// if it fits there, else shorter down to the minimum, else starting further back; null if nothing fits.
    /// </summary>
    public GridCard? AddReading(string id, int col, int row)
    {
        if (!IsSeparator) return null;
        bool h = IsHorizontal;
        int at = h ? col : row, min = Separators.MinLength(h, CellSize);
        for (int len = Math.Max(min, Separators.NewLength(h, CellSize)); len >= min; len--)
            for (int start = at; start > at - len; start--)
            {
                var r = h ? new GridCard(id, start, 0, len, H) : new GridCard(id, 0, start, W, len);
                if (InnerFits(r)) return this with { Inner = [.. Inner ?? [], r] };
            }
        return null;
    }

    /// <summary>
    /// Turns the former fixed placeholder blocks (<see cref="Slots"/>: 2×2 blocks right of the head, then below it, 2×1
    /// in a single leftover row) into placed readings at the same cells.
    /// </summary>
    public GridCard ConvertSlots()
    {
        if (Slots is null) return this;
        var inner = (Inner ?? []).ToList();
        if (HeadSize is { } head)
        {
            var blocks = new List<(int Col, int Row, int H)>();
            void Blocks(int col0, int col1, int row0, int row1)
            {
                for (int j = row0; j < row1; j += 2)
                    for (int i = col0; i + 1 < col1; i += 2) blocks.Add((i, j, j + 1 < row1 ? 2 : 1));
            }
            Blocks(head.W, W, 0, Math.Min(head.H, H));
            Blocks(0, W, head.H, H);
            for (int s = 0; s < Math.Min(Slots.Count, blocks.Count); s++)
                if (Slots[s] is { } id) inner.Add(new GridCard(id, blocks[s].Col, blocks[s].Row, 2, blocks[s].H));
        }
        return (this with { Slots = null, Inner = inner.Count > 0 ? inner : null }).FitInner();
    }

    /// <summary>The reading shown in head stat <paramref name="index"/>: the chosen one, else the default for the content.</summary>
    public string? HeadAt(int index) =>
        Head is { } h && index >= 0 && index < h.Count && h[index] is { } id ? id : HeadStats.Default(Content, index);

    public bool Covers(int col, int row) => col >= Col && col < Col + W && row >= Row && row < Row + H;

    public bool Overlaps(GridCard other) =>
        Col < other.Col + other.W && other.Col < Col + W && Row < other.Row + other.H && other.Row < Row + H;
}

/// <summary>
/// The panel's cards on a grid of <see cref="Columns"/> × <see cref="Rows"/> small cells (18 × 5 under a header bar). Every card covers a rectangle of whole cells, stays inside the
/// grid and overlaps no other card; free cells stay empty. The operations return a new grid, or the same grid when the
/// change isn't possible (it would leave the grid or overlap another card). Saved in panel-settings.json on lock.
/// </summary>
public sealed record CardGrid(IReadOnlyList<GridCard> Cards,
    [property: JsonIgnore] int Columns = GridGeometry.DefaultColumns, [property: JsonIgnore] int Rows = GridGeometry.DefaultRows,
    [property: JsonIgnore] CellSize CellSize = CellSize.Medium,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<GridLine>? Lines = null)
{
    // --- lines (separators drawn in the gaps, taking no cell) ---

    /// <summary>The lines fitted to this grid's size; those that can't be are dropped (reported).</summary>
    IReadOnlyList<GridLine>? FitLines(int columns, int rows, Action<string>? warn)
    {
        if (Lines is null) return null;
        var kept = new List<GridLine>();
        foreach (var l in Lines)
        {
            if (l?.FittedTo(columns, rows) is not { } f) { warn?.Invoke("Card grid: a line no longer fits the grid; removed."); continue; }
            if (f != l) warn?.Invoke($"Card grid: a line moved into the {columns} × {rows} grid.");
            kept.Add(f);
        }
        return kept.Count > 0 ? kept : null;
    }

    /// <summary>
    /// Adds a line next to cell (<paramref name="col"/>, <paramref name="row"/>), across the whole grid: a horizontal
    /// one in the gap under the cell's row (above it on the last row), a vertical one in the gap right of its column
    /// (left of it on the last column). Unchanged if the grid has no such gap.
    /// </summary>
    public CardGrid AddLine(bool horizontal, int col, int row)
    {
        int gaps = horizontal ? Rows - 1 : Columns - 1;
        if (gaps < 1) return this;
        int line = horizontal ? Math.Min(row + 1, gaps) : Math.Min(col + 1, gaps);
        var l = new GridLine(horizontal, line, 0, horizontal ? Columns : Rows);
        return this with { Lines = [.. Lines ?? [], l] };
    }

    /// <summary>Extends only the selected line to its next perpendicular line or the edge of this grid.</summary>
    public CardGrid ExtendLineToNextBoundary(int index)
    {
        if (Lines is not { } lines || (uint)index >= (uint)lines.Count) return this;
        var line = lines[index];
        int along = line.Horizontal ? Columns : Rows;
        var full = line with { Length = along - line.Start };
        int end = along;
        foreach (var other in lines)
            if (full.Intersects(other)) end = Math.Min(end, other.Line);
        var extended = line with { Length = end - line.Start };
        return extended == line ? this : SetLine(index, extended);
    }

    /// <summary>Converts empty separator cards to gap lines; separators with readings remain as cards.</summary>
    public CardGrid ConvertEmptySeparatorsToLines(GridGeometry geometry, Action<string>? info = null)
    {
        var cards = new List<GridCard>();
        var lines = Lines?.ToList() ?? [];
        bool converted = false;
        foreach (var card in Cards)
        {
            if (!card.IsSeparator || card.Inner is { Count: > 0 })
            {
                cards.Add(card);
                continue;
            }

            var rect = geometry.Rect(card);
            bool horizontal = card.IsHorizontal;
            int gap = horizontal
                ? rect.Top + rect.Height / 2 < CanvasGeometry.SurfaceH / 2 ? card.Row + card.H : card.Row
                : rect.Left + rect.Width / 2 < CanvasGeometry.SurfaceW / 2 ? card.Col + card.W : card.Col;
            var line = new GridLine(horizontal, gap, horizontal ? card.Col : card.Row, horizontal ? card.W : card.H);
            if (!line.Fits(Columns, Rows))
            {
                cards.Add(card);
                continue;
            }

            if (!lines.Contains(line)) lines.Add(line);
            converted = true;
            info?.Invoke($"Card grid: converted empty {(horizontal ? "horizontal" : "vertical")} separator at {gap} into a movable line.");
        }

        return converted ? this with { Cards = cards, Lines = lines.Count > 0 ? lines : null } : this;
    }

    /// <summary>Gives line <paramref name="index"/> a new place and run; unchanged if it wouldn't fit.</summary>
    public CardGrid SetLine(int index, GridLine line) =>
        Lines is not { } lines || index < 0 || index >= lines.Count || !line.Fits(Columns, Rows) || line.Horizontal != lines[index].Horizontal
            ? this : this with { Lines = lines.Select((l, i) => i == index ? line : l).ToList() };

    /// <summary>Removes line <paramref name="index"/>.</summary>
    public CardGrid RemoveLine(int index) =>
        Lines is not { } lines || index < 0 || index >= lines.Count ? this
            : this with { Lines = lines.Count == 1 ? null : lines.Where((_, i) => i != index).ToList() };

    /// <summary>The smallest card on this grid's cells (2×1 on Medium).</summary>
    [JsonIgnore]
    public (int W, int H) MinCard => CellScale.MinCard(CellSize);

    /// <summary>
    /// The smallest width and height of a content on <paramref name="size"/> cells: one cell for a separator, else the
    /// smallest its variants need (2×1 Medium cells; a temperature 2 wide or 1 tall: not every size above it fits, see <see cref="SizeFits"/>).
    /// </summary>
    public static (int W, int H) MinSizeOf(string content, CellSize size) =>
        Separators.Is(content) ? (1, 1) : CardCatalog.Find(content) is { } c
            ? c.Kind == CardKind.DriveOverview ? (3, 7) : c.MinSize(size)
            : CellScale.MinCard(size);

    /// <summary>True if a <paramref name="w"/>×<paramref name="h"/> card of <paramref name="content"/> has a variant to draw (at least its minimum otherwise).</summary>
    public static bool SizeFits(string content, int w, int h, CellSize size) =>
        CardCatalog.Find(content) is { Kind: not (CardKind.Separator or CardKind.DriveOverview) } c && !Separators.Is(content)
            ? c.Fits(w, h, size)
            : MinSizeOf(content, size) is var m && w >= m.W && h >= m.H;

    /// <summary>The smallest size of <paramref name="card"/> on this grid's cells.</summary>
    public (int W, int H) MinSizeOf(GridCard card) => MinSizeOf(card.Content, CellSize);

    /// <summary>The cards, each told the cell size <paramref name="size"/>.</summary>
    static List<GridCard> Stamp(IEnumerable<GridCard> cards, CellSize size) =>
        cards.Select(c => c.CellSize == size ? c : c with { CellSize = size }).ToList();

    /// <summary>
    /// The default cards, on the 18 × 5 header-bar grid: three 6×4 overviews (full head), each with three 2×1 one-line
    /// cards under it (the fans and drive temperatures).
    /// </summary>
    public static readonly CardGrid Default = new(
    [
        new("overview.cpu", 0, 0, 6, 4), new("fan.aio", 0, 4, 2, 1), new("fan.cpu", 2, 4, 2, 1), new("fan.cpuopt", 4, 4, 2, 1),
        new("overview.gpu1", 6, 0, 6, 4), new("gpu1.fan", 6, 4, 2, 1), new("fan.chassis3", 8, 4, 2, 1), new("drive1.temp", 10, 4, 2, 1),
        new("overview.gpu2", 12, 0, 6, 4), new("gpu2.fan", 12, 4, 2, 1), new("fan.chassis5", 14, 4, 2, 1), new("drive2.temp", 16, 4, 2, 1),
    ]);

    public static readonly CardGrid Empty = new([]);

    public bool InBounds(GridCard c) => SizeFits(c.Content, c.W, c.H, CellSize) && c.Col >= 0 && c.Row >= 0
        && c.Col + c.W <= Columns && c.Row + c.H <= Rows;

    /// <summary>
    /// The grid for <paramref name="columns"/> × <paramref name="rows"/> cells of <paramref name="size"/> (default: this
    /// grid's), when bars take space or give it back: cards whose top-left cell is outside are removed, others are shrunk
    /// to fit; each change is reported. Cards keep their cells; <see cref="ConvertTo"/> moves them to another cell size.
    /// </summary>
    public CardGrid WithBounds(int columns, int rows, Action<string>? warn = null, CellSize? size = null)
    {
        var cellSize = size ?? CellSize;
        var kept = new List<GridCard>();
        foreach (var c in Stamp(Cards, cellSize))
        {
            var (minW, minH) = MinSizeOf(c.Content, cellSize);
            if (c.Col + minW > columns || c.Row + minH > rows)
            {
                warn?.Invoke($"Card grid: \"{c.Content}\" at column {c.Col + 1}, row {c.Row + 1} no longer fits the {columns} × {rows} grid; removed.");
                continue;
            }
            int w = Math.Min(c.W, columns - c.Col), h = Math.Min(c.H, rows - c.Row);
            if (w != c.W || h != c.H) warn?.Invoke($"Card grid: \"{c.Content}\" shrunk from {c.W}×{c.H} to {w}×{h} to fit the {columns} × {rows} grid.");
            kept.Add(w != c.W || h != c.H ? (c with { W = w, H = h }).FitInner() : c);   // placed readings past the new edge go
        }
        return new CardGrid(kept, columns, rows, cellSize, FitLines(columns, rows, warn));
    }

    public CardGrid WithBounds(GridGeometry geometry, Action<string>? warn = null) =>
        WithBounds(geometry.Columns, geometry.Rows, warn, geometry.Size);

    /// <summary>True if <paramref name="card"/> stays inside the grid and overlaps no card (except the one at <paramref name="ignore"/>).</summary>
    public bool Fits(GridCard card, int ignore = -1) =>
        InBounds(card) && !Cards.Where((c, i) => i != ignore).Any(c => c.Overlaps(card));

    public bool IsFree(int col, int row) => col >= 0 && row >= 0 && col < Columns && row < Rows && !Cards.Any(c => c.Covers(col, row));

    /// <summary>Every cell no card covers, row by row.</summary>
    public IEnumerable<(int Col, int Row)> FreeCells()
    {
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
                if (IsFree(c, r)) yield return (c, r);
    }

    /// <summary>Index of the card covering a cell, or −1.</summary>
    public int CardAt(int col, int row)
    {
        for (int i = 0; i < Cards.Count; i++) if (Cards[i].Covers(col, row)) return i;
        return -1;
    }

    /// <summary>
    /// Adds <paramref name="content"/> with its top-left at a cell: at <paramref name="size"/> if it fits there, else the
    /// largest smaller size that fits (most cells first, then widest), down to the smallest card. Unchanged if nothing
    /// fits there. <paramref name="size"/> is in this grid's cells.
    /// </summary>
    public CardGrid Add(string content, int col, int row, (int W, int H) size)
    {
        var (minW, minH) = MinSizeOf(content, CellSize);
        var sizes = from w in Enumerable.Range(minW, Math.Max(1, size.W - minW + 1))
                    from h in Enumerable.Range(minH, Math.Max(1, size.H - minH + 1))
                    orderby w * h descending, w descending
                    select (w, h);
        foreach (var (w, h) in sizes)
        {
            var card = new GridCard(content, col, row, w, h) { CellSize = CellSize };
            if (Fits(card)) return this with { Cards = [.. Cards, card] };
        }
        return this;
    }

    CardGrid Replace(int index, GridCard card) =>
        index < 0 || index >= Cards.Count || !Fits(card, index) ? this : this with { Cards = Cards.Select((c, i) => i == index ? card : c).ToList() };

    public CardGrid Move(int index, int col, int row) =>
        index < 0 || index >= Cards.Count ? this : Replace(index, Cards[index] with { Col = col, Row = row });

    /// <summary>Gives a card a new position and size (a resize from any edge); unchanged if it wouldn't fit.</summary>
    public CardGrid Reframe(int index, int col, int row, int w, int h) =>
        index < 0 || index >= Cards.Count ? this : Replace(index, (Cards[index] with { Col = col, Row = row, W = w, H = h }).FitInner());

    public CardGrid Resize(int index, int w, int h) =>
        index < 0 || index >= Cards.Count ? this : Replace(index, (Cards[index] with { W = w, H = h }).FitInner());

    // --- readings placed inside an overview card ---

    CardGrid WithCard(int index, GridCard card) => this with { Cards = Cards.Select((c, i) => i == index ? card : c).ToList() };

    /// <summary>
    /// Places reading <paramref name="id"/> in the free area of card <paramref name="index"/> at inner cell (col, row),
    /// at the smallest card's size (2×1 on Medium), starting further left when the clicked cell is near the end of its
    /// row. Unchanged if it doesn't fit there.
    /// </summary>
    public CardGrid AddInner(int index, string id, int col, int row)
    {
        if (index < 0 || index >= Cards.Count) return this;
        var card = Cards[index];
        if (card.IsSeparator) return card.AddReading(id, col, row) is { } placed ? WithCard(index, placed) : this;
        var (minW, minH) = MinCard;
        foreach (var c in Enumerable.Range(0, minW).Select(d => col - d))
        {
            var item = new GridCard(id, c, row, minW, minH);
            if (card.InnerFits(item)) return WithCard(index, card with { Inner = [.. card.Inner ?? [], item] });
        }
        return this;
    }

    /// <summary>Shows another reading in placed reading <paramref name="item"/> of a card; null removes it.</summary>
    public CardGrid SetInner(int index, int item, string? id)
    {
        if (index < 0 || index >= Cards.Count || Cards[index].Inner is not { } inner || item < 0 || item >= inner.Count) return this;
        var list = inner.ToList();
        if (id is null) list.RemoveAt(item);
        else list[item] = list[item] with { Content = id };
        return WithCard(index, Cards[index] with { Inner = list.Count > 0 ? list : null });
    }

    /// <summary>Gives placed reading <paramref name="item"/> a new card-relative rectangle; unchanged if it wouldn't fit.</summary>
    public CardGrid ReframeInner(int index, int item, int col, int row, int w, int h)
    {
        if (index < 0 || index >= Cards.Count || Cards[index].Inner is not { } inner || item < 0 || item >= inner.Count) return this;
        var c = inner[item] with { Col = col, Row = row, W = w, H = h };
        if (!Cards[index].InnerFits(c, item)) return this;
        var list = inner.ToList();
        list[item] = c;
        return WithCard(index, Cards[index] with { Inner = list });
    }

    /// <summary>Shows another content in the same card (same place and size); the head stat choices go back to the defaults.</summary>
    public CardGrid Show(int index, string content) =>
        index < 0 || index >= Cards.Count || content == "overview.drives" &&
        (Cards[index].W < 3 || Cards[index].H < 7) ? this : this with
        {
            Cards = Cards.Select((c, i) => i == index ? (c with { Content = content, Head = c.Content == content ? c.Head : null }).FitInner() : c).ToList(),
        };

    /// <summary>
    /// Shows reading <paramref name="id"/> in head stat <paramref name="stat"/> of an overview card; null or the stat's
    /// default reading puts the default back; <see cref="HeadStats.Cleared"/> empties the stat.
    /// </summary>
    public CardGrid SetHead(int index, int stat, string? id)
    {
        if (index < 0 || index >= Cards.Count || stat < 0 || stat >= HeadStats.Count(Cards[index].Content)) return this;
        var card = Cards[index];
        var list = (card.Head ?? []).ToList();
        while (list.Count <= stat) list.Add(null);
        list[stat] = id == HeadStats.Default(card.Content, stat) ? null : id;
        var head = list.All(x => x is null) ? null : list;
        return this with { Cards = Cards.Select((c, i) => i == index ? c with { Head = head } : c).ToList() };
    }

    /// <summary>Puts card <paramref name="index"/>'s head stats back to their defaults; readings placed where they go are removed.</summary>
    public CardGrid RestoreHead(int index) =>
        index < 0 || index >= Cards.Count || Cards[index].Head is null ? this
            : this with { Cards = Cards.Select((c, i) => i == index ? (c with { Head = null }).FitInner() : c).ToList() };

    /// <summary>
    /// Converts a grid saved on the former large cells (9 × 3) to thesmall cells: columns ×2, rows scaled from 3 to
    /// <paramref name="rows"/> and rounded to whole cells, contents and placeholder readings kept. Cards that end up
    /// overlapping or too small are dropped later by <see cref="Normalise"/>.
    /// </summary>
    public CardGrid ConvertFromCoarse(int rows, Action<string>? warn = null)
    {
        int Scale(int r) => (int)Math.Round(r * rows / 3.0, MidpointRounding.AwayFromZero);
        var cards = Cards.Select(c =>
        {
            int row = Scale(c.Row), end = Scale(c.Row + c.H);
            return c with { Col = c.Col * 2, W = c.W * 2, Row = row, H = Math.Max(1, end - row) };
        }).ToList();
        warn?.Invoke($"Card grid: converted {cards.Count} cards from the former 9 × 3 grid to small cells (columns ×2, rows ×{rows}/3).");
        return this with { Cards = cards };
    }

    /// <summary>
    /// The grid moved from the cells of <paramref name="from"/> to those of <paramref name="to"/> (another cell size):
    /// every card goes to the cell lines nearest its pixel edges, grown to the smallest card if needed (towards the left
    /// or top at the grid's edge); readings placed in overview cards are converted the same way inside their card.
    /// Cards that then overlap an earlier card are dropped, and placed readings that no longer fit are removed, each
    /// reported (<see cref="Normalise"/>). Contents, head stats and placeholder readings are kept. The same grid: only
    /// fitted to it (<see cref="WithBounds(GridGeometry, Action{string}?)"/>).
    /// </summary>
    public CardGrid ConvertTo(GridGeometry from, GridGeometry to, Action<string>? warn = null)
    {
        if (from.Size == to.Size && from.Columns == to.Columns && from.Rows == to.Rows && from.Area == to.Area)
            return WithBounds(to, warn);
        // cell lines nearest [start, end] (pixels from the grid's origin), at least `min` cells, inside `count` cells
        static (int Start, int Len) Span(double start, double end, double pitch, int min, int count)
        {
            int a = (int)Math.Round(start / pitch, MidpointRounding.AwayFromZero);
            int b = (int)Math.Round((end + GridGeometry.Gap) / pitch, MidpointRounding.AwayFromZero);
            b = Math.Max(b, a + min);
            if (b > count) (a, b) = (Math.Max(0, Math.Min(a, count - min)), count);
            return (a, Math.Max(1, b - a));
        }
        double pw = to.CellW + Gap, ph = to.CellH + Gap;
        var cards = Cards.Select(c =>
        {
            var (minW, minH) = MinSizeOf(c.Content, to.Size);
            var r = from.Rect(c);
            var (col, w) = Span(r.Left - from.Area.X, r.Right - from.Area.X, pw, minW, to.Columns);
            var (row, h) = Span(r.Top - from.Area.Y, r.Bottom - from.Area.Y, ph, minH, to.Rows);
            if (!SizeFits(c.Content, w, h, to.Size) && CardCatalog.Find(c.Content) is { } content)
            {
                // between two sizes a variant fits (a temperature's 3×1 and 2×2): grow to the nearest that does
                var (gw, gh) = content.GrowToFit(w, h, to.Size);
                (col, w) = Span(r.Left - from.Area.X, r.Right - from.Area.X, pw, gw, to.Columns);
                (row, h) = Span(r.Top - from.Area.Y, r.Bottom - from.Area.Y, ph, gh, to.Rows);
            }
            var inner = c.Inner?.Select(i =>
            {
                var ir = from.Rect(i) with { X = i.Col * (from.CellW + Gap), Y = i.Row * (from.CellH + Gap) };
                // at least a placed reading's minimum along each axis (a separator's thickness is fitted afterwards)
                var (imw, imh) = !c.IsSeparator ? to.MinCard
                    : c.IsHorizontal ? (Separators.MinLength(true, to.Size), 1) : (1, Separators.MinLength(false, to.Size));
                var (ic, iw) = Span(ir.Left, ir.Right, pw, Math.Min(imw, w), w);
                var (jr, ih) = Span(ir.Top, ir.Bottom, ph, Math.Min(imh, h), h);
                return i with { Col = ic, Row = jr, W = iw, H = ih };
            }).ToList();
            return c with { Col = col, Row = row, W = w, H = h, Inner = inner, CellSize = to.Size };
        }).ToList();
        // lines: the nearest gap to their pixel position, the nearest cells along
        var lines = Lines?.Select(l =>
        {
            double at = l.Horizontal ? l.Line * (from.CellH + Gap) - Gap / 2 : l.Line * (from.CellW + Gap) - Gap / 2;
            int line = (int)Math.Round((at + Gap / 2) / (l.Horizontal ? ph : pw), MidpointRounding.AwayFromZero);
            double s = l.Start * (l.Horizontal ? from.CellW + Gap : from.CellH + Gap);
            double e = s + (l.Horizontal ? from.SpanW(l.Length) : from.SpanH(l.Length));
            var (start, len) = Span(s, e, l.Horizontal ? pw : ph, 1, l.Horizontal ? to.Columns : to.Rows);
            return l with { Line = line, Start = start, Length = len };
        }).ToList();
        warn?.Invoke($"Card grid: converted {cards.Count} cards from {from.Size.Label()} to {to.Size.Label()} cells ({to.Columns} × {to.Rows}).");
        return new CardGrid(cards, to.Columns, to.Rows, to.Size, lines is { Count: > 0 } ? lines : null).Normalise(CardCatalog.IsKnown, warn);
    }

    private const double Gap = GridGeometry.Gap;

    /// <summary>
    /// Where a copy of card <paramref name="index"/> would go: the first place of the same size that fits, in reading
    /// order from the card itself (then from the top-left corner); null if there is none.
    /// </summary>
    public (int Col, int Row)? DuplicatePlace(int index)
    {
        if (index < 0 || index >= Cards.Count) return null;
        var c = Cards[index];
        int start = c.Row * Columns + c.Col, total = Columns * Rows;
        for (int k = 1; k <= total; k++)
        {
            int at = (start + k) % total, col = at % Columns, row = at / Columns;
            if (Fits(c with { Col = col, Row = row })) return (col, row);
        }
        return null;
    }

    /// <summary>Adds a copy of card <paramref name="index"/> (content, size, style, head stats, readings) at <see cref="DuplicatePlace"/>; unchanged if there is no room.</summary>
    public CardGrid Duplicate(int index) =>
        DuplicatePlace(index) is { } at ? this with { Cards = [.. Cards, Cards[index] with { Col = at.Col, Row = at.Row }] } : this;

    /// <summary>
    /// The grid with a card for each of <paramref name="ids"/> that isn't on it yet, in order: each at the first free cell
    /// (reading order) where it fits at its default size, or the largest smaller size down to the smallest card, until no
    /// free cell is left.
    /// </summary>
    public CardGrid FillWith(IEnumerable<string> ids)
    {
        var grid = this;
        foreach (var id in ids)
        {
            if (grid.Cards.Any(c => c.Content == id) || CardCatalog.Find(id) is not { } content) continue;
            var size = content.DefaultSizeFor(CellSize);
            CardGrid? next = null;
            foreach (var (col, row) in grid.FreeCells())
                if (grid.Add(id, col, row, size) is var added && added != grid) { next = added; break; }
            if (next is null) break;   // no free cell takes even the smallest card
            grid = next;
        }
        return grid;
    }

    /// <summary>
    /// The layout mirrored left ↔ right (<paramref name="horizontal"/>) or top ↔ bottom: every card and separator moves to
    /// the mirror cells, and the readings along a separator in that direction are mirrored too. CPU / GPU cards keep
    /// their head top-left, with their placed readings where they were.
    /// </summary>
    public CardGrid Flip(bool horizontal) => this with
    {
        Lines = Lines?.Select(l => l.Horizontal == horizontal
            ? l with { Start = (horizontal ? Columns : Rows) - l.Start - l.Length }
            : l with { Line = (horizontal ? Columns : Rows) - l.Line }).ToList(),
        Cards = Cards.Select(c =>
        {
            var moved = horizontal ? c with { Col = Columns - c.Col - c.W } : c with { Row = Rows - c.Row - c.H };
            if (!c.IsSeparator || c.Inner is null || c.IsHorizontal != horizontal) return moved;
            return moved with
            {
                Inner = c.Inner.Select(r => horizontal ? r with { Col = c.W - r.Col - r.W } : r with { Row = c.H - r.Row - r.H })
                    .OrderBy(r => horizontal ? r.Col : r.Row).ToList(),
            };
        }).ToList(),
    };

    /// <summary>Gives card <paramref name="index"/> renamed labels (default text → text shown); entries with an empty or unchanged text are dropped, none: the defaults.</summary>
    public CardGrid SetLabels(int index, IReadOnlyDictionary<string, string>? labels)
    {
        if (index < 0 || index >= Cards.Count) return this;
        var kept = labels?.Where(kv => !string.IsNullOrWhiteSpace(kv.Value) && kv.Value.Trim() != kv.Key)
            .ToDictionary(kv => kv.Key, kv => kv.Value.Trim());
        return WithCard(index, Cards[index] with { Labels = kept is { Count: > 0 } ? kept : null });
    }

    /// <summary>Gives text card <paramref name="index"/> its text (empty: none).</summary>
    public CardGrid SetText(int index, string? text) =>
        index < 0 || index >= Cards.Count ? this
            : WithCard(index, Cards[index] with { Text = string.IsNullOrWhiteSpace(text) ? null : text.Trim() });

    /// <summary>Removes every reading placed in card or separator <paramref name="index"/>.</summary>
    public CardGrid ClearReadings(int index) =>
        index < 0 || index >= Cards.Count || Cards[index].Inner is null ? this : WithCard(index, Cards[index] with { Inner = null });

    /// <summary>Fills separator <paramref name="index"/> with the readings <paramref name="ids"/> (see <see cref="GridCard.FillReadings"/>).</summary>
    public CardGrid FillSeparator(int index, IEnumerable<string> ids) =>
        index < 0 || index >= Cards.Count || !Cards[index].IsSeparator ? this : WithCard(index, Cards[index].FillReadings(ids));

    /// <summary>Gives card <paramref name="index"/> the plain style (no background, border or tint; for a separator, no colour line) or the usual one.</summary>
    public CardGrid SetPlain(int index, bool plain) =>
        index < 0 || index >= Cards.Count ? this : WithCard(index, Cards[index] with { Plain = plain });

    /// <summary>Gives card <paramref name="index"/> gauges of <paramref name="shape"/> (stored: a reading tile's default is a bar, a gauge's a ring).</summary>
    public CardGrid SetGauge(int index, GaugeShape shape) =>
        index < 0 || index >= Cards.Count ? this : WithCard(index, Cards[index] with { Gauge = shape });

    /// <summary>Makes the memory readings of card <paramref name="index"/> show their total ("11.6 / 64 GB") or only the used amount.</summary>
    public CardGrid SetShowTotal(int index, bool show) =>
        index < 0 || index >= Cards.Count ? this : WithCard(index, Cards[index] with { ShowTotal = show });

    /// <summary>Makes card <paramref name="index"/>'s readings show their maximum ("62 / 95°C") or only their value.</summary>
    public CardGrid SetShowMax(int index, bool show) =>
        index < 0 || index >= Cards.Count ? this : WithCard(index, Cards[index] with { ShowMax = show });

    /// <summary>Gives card <paramref name="index"/> its own maximum (null: the rated one).</summary>
    public CardGrid SetMax(int index, double? max) =>
        index < 0 || index >= Cards.Count ? this : WithCard(index, Cards[index] with { Max = max });

    /// <summary>Gives every card (not separators) gauges of <paramref name="shape"/>.</summary>
    public CardGrid SetGaugeAll(GaugeShape shape) => this with
    {
        Cards = Cards.Select(c => c.IsSeparator ? c : c with { Gauge = shape }).ToList(),
    };

    public CardGrid Remove(int index) =>
        index < 0 || index >= Cards.Count ? this : this with { Cards = Cards.Where((_, i) => i != index).ToList() };

    /// <summary>
    /// Makes a loaded grid usable: cards with an unknown content, outside the grid or overlapping an earlier card are
    /// dropped, each reported through <paramref name="warn"/>.
    /// </summary>
    public CardGrid Normalise(Func<string, bool> isKnown, Action<string>? warn = null)
    {
        var kept = new List<GridCard>();
        foreach (var raw in Cards ?? [])
        {
            if (raw is null) continue;
            var c = raw with { CellSize = CellSize };
            string where = $"\"{c.Content}\" at column {c.Col + 1}, row {c.Row + 1} ({c.W}×{c.H})";
            if (c.Content is null || !isKnown(c.Content)) warn?.Invoke($"Card grid: unknown card {where}; dropped.");
            else if (!InBounds(c)) warn?.Invoke($"Card grid: card {where} is outside the grid; dropped.");
            else if (kept.Any(k => k.Overlaps(c))) warn?.Invoke($"Card grid: card {where} overlaps another card; dropped.");
            else
            {
                var slots = c.Slots?.ToList();
                for (int i = 0; slots is not null && i < slots.Count; i++)
                    if (slots[i] is { } id && !SensorCatalog.IsKnown(id))
                    {
                        warn?.Invoke($"Card grid: unknown reading \"{id}\" in placeholder {i + 1} of {where}; left empty.");
                        slots[i] = null;
                    }
                var inner = c.Inner?.Where(x => x is not null).ToList();
                if (inner?.RemoveAll(x => x.Content is null || !SensorCatalog.IsKnown(x.Content)) > 0)
                    warn?.Invoke($"Card grid: unknown readings placed in {where}; removed.");
                var head = c.Head?.ToList();
                for (int i = 0; head is not null && i < head.Count; i++)
                    if (head[i] is { } id && id != HeadStats.Cleared && !SensorCatalog.IsKnown(id))
                    {
                        warn?.Invoke($"Card grid: unknown reading \"{id}\" in head stat {i + 1} of {where}; default shown.");
                        head[i] = null;
                    }
                int before = (inner?.Count ?? 0) + (slots?.Count(x => x is not null) ?? 0);
                var card = (c with { Slots = slots, Head = head, Inner = inner }).ConvertSlots().FitInner();
                if ((card.Inner?.Count ?? 0) < before)
                    warn?.Invoke($"Card grid: {before - (card.Inner?.Count ?? 0)} reading(s) placed in {where} no longer fit; removed.");
                kept.Add(card);
            }
        }
        return new CardGrid(kept, Columns, Rows, CellSize, FitLines(Columns, Rows, warn));
    }
}
