// Cell size presets: grid per size, conversion of Medium cell counts, smallest card per size.
using PcStatDisplay.Layout;

namespace PcStatDisplay.Tests;

/// <summary>The grid at each cell size (Canvas ▸ Cell size) and the conversion of Medium cell counts.</summary>
public class CellSizeTests
{
    [Theory]
    [InlineData(CellSize.ExtraSmall, 30, 7, 2)]
    [InlineData(CellSize.Small, 23, 6, 1)]
    [InlineData(CellSize.Medium, 18, 4, 1)]
    [InlineData(CellSize.Large, 14, 3, 1)]
    [InlineData(CellSize.ExtraLarge, 11, 2, 1)]
    public void Grid_under_a_header_per_cell_size(CellSize size, int cols, int rows, int stripRows)
    {
        var c = BarLayout.For(PanelBars.StandardHeader, size);
        Assert.Equal((cols, rows), (c.Grid.Columns, c.Grid.Rows));
        Assert.Equal(size, c.Grid.Size);
        Assert.Equal(stripRows, c.StripRows);
        Assert.True(c.Grid.CellW >= size.MinSide() && c.Grid.CellH >= size.MinSide(), $"{c.Grid.CellW} × {c.Grid.CellH}");
        Assert.True(c.Header!.Value.Height >= CanvasGeometry.StripH, $"header {c.Header.Value.Height} px");
    }

    [Fact]
    public void Medium_is_the_default_geometry()
    {
        Assert.Equal(CellSize.Medium, default(CellSize));
        Assert.Equal(CellSize.Medium, BarLayout.For(PanelBars.None).Grid.Size);
        Assert.Equal(CellSize.Medium, GridGeometry.Standard.Size);
    }

    [Fact]
    public void Medium_counts_are_unchanged()
    {
        foreach (var c in CardCatalog.All)
        {
            Assert.Equal(c.DefaultSize, CellScale.Cells(CellSize.Medium, c.DefaultSize));
            foreach (var v in c.Variants) Assert.Equal((v.MinW, v.MinH), CardContent.MinCells(v, CellSize.Medium));
        }
        Assert.Equal((2, 1), CellScale.MinCard(CellSize.Medium));
    }

    [Theory]
    [InlineData(CellSize.ExtraSmall, 2, 1, 4, 2)]
    [InlineData(CellSize.Small, 2, 1, 3, 2)]
    [InlineData(CellSize.Large, 2, 1, 2, 1)]
    [InlineData(CellSize.ExtraLarge, 2, 1, 2, 1)]
    [InlineData(CellSize.Large, 6, 4, 5, 4)]
    [InlineData(CellSize.ExtraLarge, 6, 4, 4, 3)]
    [InlineData(CellSize.Small, 6, 4, 8, 5)]
    public void Medium_counts_convert_to_the_fewest_cells_covering_the_span(CellSize size, int w, int h, int ew, int eh)
    {
        Assert.Equal((ew, eh), CellScale.Cells(size, w, h));
    }

    [Fact]
    public void Converted_counts_cover_the_Medium_span()
    {
        foreach (var size in CellSizes.All)
        {
            var r = CellScale.Reference(size);
            for (int w = 1; w <= 18; w++)
                for (int h = 1; h <= 5; h++)
                {
                    var (cw, ch) = CellScale.Cells(size, w, h);
                    Assert.True(r.SpanW(cw) >= GridGeometry.Standard.SpanW(w) - 0.5, $"{size} {w}");
                    Assert.True(r.SpanH(ch) >= GridGeometry.Standard.SpanH(h) - 0.5, $"{size} {h}");
                    Assert.True(cw == 1 || r.SpanW(cw - 1) < GridGeometry.Standard.SpanW(w) - 0.5, $"{size} {w}: not the fewest");
                    Assert.True(ch == 1 || r.SpanH(ch - 1) < GridGeometry.Standard.SpanH(h) - 0.5, $"{size} {h}: not the fewest");
                }
        }
    }

    [Theory]
    [InlineData("extraSmall", CellSize.ExtraSmall)]
    [InlineData("small", CellSize.Small)]
    [InlineData("medium", CellSize.Medium)]
    [InlineData("large", CellSize.Large)]
    [InlineData("extraLarge", CellSize.ExtraLarge)]
    [InlineData("ExtraLarge", CellSize.ExtraLarge)]
    public void Keys_round_trip(string key, CellSize size)
    {
        Assert.True(CellSizes.TryParse(key, out var parsed));
        Assert.Equal(size, parsed);
        Assert.Equal(key.ToLowerInvariant(), size.Key().ToLowerInvariant());
    }

    [Fact]
    public void Unknown_key_is_Medium()
    {
        Assert.False(CellSizes.TryParse("huge", out var s));
        Assert.Equal(CellSize.Medium, s);
    }

    [Fact]
    public void Smallest_card_on_Small_cells()
    {
        var g = BarLayout.For(PanelBars.StandardHeader, CellSize.Small).Grid;
        var grid = CardGrid.Empty.WithBounds(g);
        Assert.Equal((3, 2), grid.MinCard);
        Assert.True(grid.Fits(new GridCard("temp.tctl", 0, 0, 3, 2)));
        Assert.False(grid.Fits(new GridCard("temp.tctl", 0, 0, 2, 1)));
        Assert.False(grid.Fits(new GridCard("temp.tctl", 0, 0, 3, 1)));
        // adding a reading too big for the space left: down to 3×2, not below
        var added = grid.Add("temp.tctl", 20, 4, (3, 3));
        Assert.Equal(new GridCard("temp.tctl", 20, 4, 3, 2) { CellSize = CellSize.Small }, added.Cards.Single());
        Assert.Empty(grid.Add("temp.tctl", 21, 0, (3, 2)).Cards);   // 2 columns left
    }

    [Fact]
    public void Smallest_card_bounds_shrinking_and_resizing_on_Small_cells()
    {
        var g = BarLayout.For(PanelBars.StandardHeader, CellSize.Small).Grid;
        var grid = new CardGrid([new("temp.tctl", 21, 0, 2, 2)], 30, 6, CellSize.Small).WithBounds(g);
        Assert.Empty(grid.Cards);   // only 2 columns left from column 22: can't keep 3×2
        var card = new GridCard("temp.tctl", 0, 0, 6, 4) { CellSize = CellSize.Small };
        var resized = g.Resize(card, ResizeEdge.Right, new System.Windows.Point(g.Area.X, g.Area.Y));
        Assert.Equal(3, resized.W);
    }

    [Theory]
    [InlineData(CellSize.Medium, 2, 2, 6, 4)]
    [InlineData(CellSize.Small, 3, 3, 8, 5)]
    [InlineData(CellSize.Large, 2, 2, 5, 4)]
    [InlineData(CellSize.ExtraLarge, 2, 2, 4, 3)]
    public void Default_sizes_follow_the_cell_size(CellSize size, int rw, int rh, int ow, int oh)
    {
        Assert.Equal((rw, rh), CardCatalog.Find("temp.tctl")!.DefaultSizeFor(size));
        Assert.Equal((ow, oh), CardCatalog.Find("overview.cpu")!.DefaultSizeFor(size));
        Assert.Equal("head", CardCatalog.Find("overview.cpu")!.VariantFor(ow, oh, size).Name);
        Assert.Equal("tile", CardCatalog.Find("temp.tctl")!.VariantFor(rw, rh, size).Name);
    }

    [Fact]
    public void Head_size_follows_the_cell_size()
    {
        var cpu = new GridCard("overview.cpu", 0, 0, 4, 3) { CellSize = CellSize.ExtraLarge };
        Assert.Equal((4, 3), cpu.HeadSize);
        Assert.False(cpu.HasInnerArea);
        Assert.Equal("head", CardCatalog.Find("overview.cpu")!.VariantFor(4, 3, CellSize.ExtraLarge).Name);
        Assert.Equal("gauge", CardCatalog.Find("overview.cpu")!.VariantFor(4, 3).Name);
        Assert.True((cpu with { W = 6 }).HasInnerArea);
    }

    static GridGeometry Header(CellSize size) => CanvasGeometry.For(size).Grid;

    [Fact]
    public void Reading_card_keeps_its_place_on_Large_cells()
    {
        var grid = new CardGrid([new("temp.tctl", 0, 0, 2, 2)]);
        var log = new List<string>();
        var large = grid.ConvertTo(Header(CellSize.Medium), Header(CellSize.Large), log.Add);
        Assert.Equal((14, 4, CellSize.Large), (large.Columns, large.Rows, large.CellSize));
        Assert.Equal(new GridCard("temp.tctl", 0, 0, 2, 2) { CellSize = CellSize.Large }, large.Cards.Single());
        Assert.Contains(log, l => l.Contains("from Medium to Large"));
    }

    [Fact]
    public void Conversion_keeps_contents_and_head_stats_and_grows_to_the_smallest_card()
    {
        var head = new List<string?> { "temp.vrm" };
        var grid = new CardGrid([new("overview.cpu", 0, 0, 6, 4, null, head), new("fan.aio", 6, 0, 2, 1)]);
        var small = grid.ConvertTo(Header(CellSize.Medium), Header(CellSize.Small));
        Assert.Equal(2, small.Cards.Count);
        Assert.Equal("overview.cpu", small.Cards[0].Content);
        Assert.Equal(head, small.Cards[0].Head);
        Assert.Equal("head", CardCatalog.Find("overview.cpu")!.VariantFor(small.Cards[0].W, small.Cards[0].H, CellSize.Small).Name);
        Assert.True(small.Cards[1].W >= 3 && small.Cards[1].H >= 2, $"{small.Cards[1]}");
        Assert.All(small.Cards, c => Assert.True(small.InBounds(c), $"{c}"));
    }

    [Fact]
    public void Overlapping_results_drop_the_later_card()
    {
        // three 2×1 lines side by side on Medium: on Extra large cells (2×1 ≈ 224 px wide) they can't all stay
        var grid = new CardGrid([new("fan.aio", 0, 4, 2, 1), new("fan.cpu", 2, 4, 2, 1), new("fan.cpuopt", 4, 4, 2, 1)]);
        var log = new List<string>();
        var xl = grid.ConvertTo(Header(CellSize.Medium), Header(CellSize.ExtraLarge), log.Add);
        Assert.True(xl.Cards.Count < 3);
        Assert.Equal("fan.aio", xl.Cards[0].Content);
        Assert.Contains(log, l => l.Contains("overlaps another card; dropped"));
        for (int i = 0; i < xl.Cards.Count; i++)
            for (int j = i + 1; j < xl.Cards.Count; j++) Assert.False(xl.Cards[i].Overlaps(xl.Cards[j]));
    }

    [Fact]
    public void Placed_readings_are_converted_inside_their_card()
    {
        var cpu = new GridCard("overview.cpu", 0, 0, 8, 4, Inner: [new("temp.tctl", 6, 0, 2, 2)]);
        var large = new CardGrid([cpu]).ConvertTo(Header(CellSize.Medium), Header(CellSize.Large));
        var card = large.Cards.Single();
        Assert.True(card.Inner is { Count: 1 }, $"{card} head {card.HeadSize} inner {string.Join(",", card.Inner ?? [])}");
        var inner = card.Inner![0];
        Assert.Equal("temp.tctl", inner.Content);
        Assert.True(card.InnerFits(inner, 0), $"{card} {inner}");
    }

    [Fact]
    public void Same_grid_only_fits_it()
    {
        var none = BarLayout.For(PanelBars.None).Grid;
        Assert.Equal(CardGrid.Default.Cards, CardGrid.Default.ConvertTo(none, none).Cards);
    }

    [Fact]
    public void Default_layout_has_its_header_as_a_separator()
    {
        // written for the former 18 × 5 grid under a 48 px header: on today's 18 × 5 surface the header is a horizontal
        // separator in the top row, the three overviews keep their full head below it, and the row of line cards
        // under them no longer fits
        var log = new List<string>();
        var grid = LayoutPresets.Default(CellSize.Medium, log.Add);
        Assert.Equal((18, 5), (grid.Columns, grid.Rows));
        Assert.Equal([Separators.Horizontal, "overview.cpu", "overview.gpu1", "overview.gpu2"], grid.Cards.Select(c => c.Content));
        var header = grid.Cards[0];
        Assert.Equal((0, 0, 18, 1), (header.Col, header.Row, header.W, header.H));
        Assert.Equal(["sys.uptime", "net.down", "net.up", "sys.date", "sys.clock"], header.Inner!.Select(r => r.Content));
        Assert.All(grid.Cards.Skip(1), c => Assert.Equal("head", CardCatalog.Find(c.Content)!.VariantFor(c.W, c.H).Name));
        Assert.Contains(log, l => l.Contains("dropped"));
        Assert.Contains(log, l => l.Contains("Default layout: no room on Medium cells for temp.tctl"));   // the extras
        // without bars nothing changes
        Assert.Equal(CardGrid.Default.Cards,
            BarLayout.ToSeparators(CardGrid.Default, PanelBars.None, BarLayout.AuthoredGrid(PanelBars.None), CellSize.Medium).Cards);
    }

    [Fact]
    public void Default_layout_adds_its_extras_beside_the_overviews_on_extra_small_cells()
    {
        // the overviews come out wider than their head, with free cells too thin for a placed reading: each is cut to its
        // head's width and its readings share the freed columns, top to bottom
        var log = new List<string>();
        var plain = BarLayout.ToSeparators(CardGrid.Default, PanelBars.StandardHeader, BarLayout.AuthoredGrid(PanelBars.StandardHeader), CellSize.ExtraSmall);
        var grid = LayoutPresets.Default(CellSize.ExtraSmall, log.Add);
        Assert.Equal(LayoutPresets.DefaultExtras, grid.Cards.Select(c => c.Content).Where(LayoutPresets.DefaultExtras.Contains));
        Assert.DoesNotContain(log, l => l.StartsWith("Default layout"));
        for (int i = 0; i < grid.Cards.Count; i++) Assert.True(grid.Fits(grid.Cards[i], i), $"{grid.Cards[i]} doesn't fit");
        Assert.Equal(plain.FreeCells(), grid.FreeCells());   // no cell left over
        foreach (var (overview, readings) in LayoutPresets.DefaultExtraGroups)
        {
            var before = plain.Cards.Single(c => c.Content == overview);
            var after = grid.Cards.Single(c => c.Content == overview);
            Assert.Equal((before.Col, before.Row, before.HeadSize!.Value.W, before.H), (after.Col, after.Row, after.W, after.H));
            var placed = readings.Select(id => grid.Cards.Single(c => c.Content == id)).ToList();
            Assert.All(placed, r => Assert.Equal((after.Col + after.W, before.W - after.W), (r.Col, r.W)));
            Assert.Equal(after.Row, placed[0].Row);
            Assert.Equal(after.H, placed.Sum(r => r.H));                     // the full height, in order
        }
        Assert.Contains(grid.Cards, c => c.Content == "fan.aio");            // the compact row is kept
    }

    [Theory]
    [InlineData(CellSize.Small)]
    [InlineData(CellSize.Medium)]
    [InlineData(CellSize.Large)]
    [InlineData(CellSize.ExtraLarge)]
    public void Default_layout_leaves_its_extras_out_where_there_is_no_room(CellSize size)
    {
        var log = new List<string>();
        var grid = LayoutPresets.Default(size, log.Add);
        Assert.DoesNotContain(grid.Cards, c => LayoutPresets.DefaultExtras.Contains(c.Content));
        Assert.Contains(log, l => l.StartsWith($"Default layout: no room on {size.Label()} cells for temp.tctl"));
        // the overviews are not cut
        var plain = BarLayout.ToSeparators(CardGrid.Default, PanelBars.StandardHeader, BarLayout.AuthoredGrid(PanelBars.StandardHeader), size);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(plain.Cards), System.Text.Json.JsonSerializer.Serialize(grid.Cards));
    }

    [Fact]
    public void Separators_hold_readings_along_their_length()
    {
        var grid = new CardGrid([]).Add(Separators.Horizontal, 0, 0, (18, 1));
        var h = Assert.Single(grid.Cards);
        Assert.Equal((0, 0, 18, 1), (h.Col, h.Row, h.W, h.H));   // as long as fits
        // a reading takes 3 columns and the full height; near the end it starts further back
        grid = grid.AddInner(0, "sys.clock", 17, 0);
        Assert.Equal(new GridCard("sys.clock", 15, 0, 3, 1), grid.Cards[0].Inner!.Single());
        Assert.True(grid.Cards[0].InnerFree(14, 0));
        Assert.False(grid.Cards[0].InnerFree(16, 0));
        // made 2 rows thick: its readings take the full height
        grid = grid.Reframe(0, 0, 0, 18, 2);
        Assert.Equal(new GridCard("sys.clock", 15, 0, 3, 2), grid.Cards[0].Inner!.Single());
        // made shorter: readings past its end are cut, then removed
        Assert.Equal(new GridCard("sys.clock", 15, 0, 2, 2), grid.Reframe(0, 0, 0, 17, 2).Cards[0].Inner!.Single());
        Assert.Null(grid.Reframe(0, 0, 0, 16, 2).Cards[0].Inner);

        // a vertical separator: at least 2×2; a reading takes 2 rows and the full width
        var v = new CardGrid([]).Add(Separators.Vertical, 16, 0, (2, 5));
        Assert.Equal((16, 0, 2, 5), (v.Cards[0].Col, v.Cards[0].Row, v.Cards[0].W, v.Cards[0].H));
        Assert.True(v.Fits(new GridCard(Separators.Vertical, 0, 0, 1, 1)));   // any size from one cell
        v = v.AddInner(0, "temp.tctl", 1, 4);
        Assert.Equal(new GridCard("temp.tctl", 0, 3, 2, 2), v.Cards[0].Inner!.Single());
        Assert.False(v.Cards[0].InnerFits(new GridCard("temp.vrm", 0, 0, 1, 2)));   // not the full width
        Assert.True(v.Cards[0].InnerFits(new GridCard("temp.vrm", 0, 0, 2, 2)));
        Assert.False(v.Cards[0].InnerFits(new GridCard("temp.vrm", 0, 0, 2, 1)));   // too short
        // one column wide: a plain line, no room for a tile: its reading goes, and it has no placeholders
        var thin = v.Reframe(0, 17, 0, 1, 5);
        Assert.Null(thin.Cards[0].Inner);
        Assert.False(thin.Cards[0].InnerFree(0, 0));
        // a horizontal separator one row thick on Extra small cells still holds one-line readings
        var xs = new CardGrid([], 30, 9, CellSize.ExtraSmall).Add(Separators.Horizontal, 0, 0, (30, 1));
        Assert.Equal(1, xs.Cards[0].H);
        Assert.Equal(new GridCard("sys.clock", 0, 0, 5, 1), xs.AddInner(0, "sys.clock", 0, 0).Cards[0].Inner!.Single());
    }

    [Theory]
    [InlineData(CellSize.ExtraSmall, 30, 2, 4)]
    [InlineData(CellSize.Small, 23, 1, 3)]
    [InlineData(CellSize.Medium, 18, 1, 2)]
    [InlineData(CellSize.Large, 14, 1, 2)]
    [InlineData(CellSize.ExtraLarge, 11, 1, 2)]
    public void Bars_are_made_of_the_grid_cells(CellSize size, int columns, int stripRows, int sideMin)
    {
        var c = BarLayout.For(new PanelBars(Header: true, Side: SideBar.Left), size);
        Assert.Equal(columns, BarLayout.StripColumns(size));
        Assert.Equal(stripRows, c.StripRows);

        // header: one placeholder per column, the cells of the surface grid's top rows
        var header = c.Slots(BarKind.Header);
        Assert.Equal(columns, header.Count);
        for (int col = 0; col < columns; col++) Assert.Equal(c.Surface.Rect(col, 0, 1, stripRows), header[col]);

        // the vertical bar is the smallest card wide, and the grid has the other columns, same cells
        Assert.Equal(c.Surface.Rect(0, stripRows, CellScale.MinCard(size).W, c.Surface.Rows - stripRows), c.Side);
        Assert.Equal(columns - CellScale.MinCard(size).W, c.Grid.Columns);
        Assert.Equal(c.Surface.CellW, c.Grid.CellW, 3);
        Assert.Equal(c.Surface.CellH, c.Grid.CellH, 3);

        // its placeholders: one per grid row, the full width of the bar; a reading covers at least 2 Medium rows
        var slots = c.Slots(BarKind.Side);
        Assert.Equal(c.Grid.Rows, slots.Count);
        for (int row = 0; row < slots.Count; row++)
        {
            var cell = c.Grid.Rect(0, row, 1, 1);
            Assert.Equal(cell.Y, slots[row].Y, 6);
            Assert.Equal(cell.Height, slots[row].Height, 6);
            Assert.Equal(c.Side!.Value.X, slots[row].X, 6);
            Assert.Equal(c.Side.Value.Width, slots[row].Width, 6);
        }
        Assert.Equal(sideMin, PanelBars.MinLength(BarKind.Side, size));
        Assert.True(c.Grid.SpanH(sideMin) >= GridGeometry.Standard.SpanH(2) - 0.5, $"{size}: a tile needs 2 Medium rows");
    }

    [Fact]
    public void Strip_readings_cover_whole_columns()
    {
        var bars = PanelBars.StandardHeader.Settle(CellSize.Medium);
        // the former 6 placeholders: readings 3 columns wide at the same place (the empty 4th one is gone)
        Assert.Equal(
            [new("sys.uptime", 0, 3), new BarReading("net.down", 3, 3), new("net.up", 6, 3), new("sys.date", 12, 3), new("sys.clock", 15, 3)],
            bars.ItemsOf(BarKind.Header));
        Assert.Empty(bars.SlotsOf(BarKind.Header));
        Assert.True(bars.IsFree(BarKind.Header, 9, CellSize.Medium));
        Assert.False(bars.IsFree(BarKind.Header, 12, CellSize.Medium));

        // add in the free columns: 3 wide; at column 11 only 9–11 are free, so it starts at 9
        var added = bars.AddItem(BarKind.Header, "temp.tctl", 11, CellSize.Medium);
        Assert.Equal(new BarReading("temp.tctl", 9, 3), added.ItemsOf(BarKind.Header)[^1]);
        Assert.Same(added, added.AddItem(BarKind.Header, "temp.vrm", 10, CellSize.Medium));   // no room left

        // resize: never below the smallest card (2 columns), never over a neighbour
        Assert.Equal(new BarReading("sys.clock", 15, 2), added.ReframeItem(BarKind.Header, 4, 15, 2, CellSize.Medium).ItemsOf(BarKind.Header)[4]);
        Assert.Same(added, added.ReframeItem(BarKind.Header, 4, 15, 1, CellSize.Medium));
        Assert.Same(added, added.ReframeItem(BarKind.Header, 4, 14, 4, CellSize.Medium));

        // empty and change
        Assert.Equal(5, added.SetItem(BarKind.Header, 0, null).ItemsOf(BarKind.Header).Count);
        Assert.Equal("temp.vrm", added.SetItem(BarKind.Header, 0, "temp.vrm").ItemsOf(BarKind.Header)[0].Id);
    }

    [Fact]
    public void Strip_readings_follow_the_cell_size()
    {
        var bars = PanelBars.StandardHeader.Settle(CellSize.Medium);
        var large = bars.ConvertTo(CellSize.Medium, CellSize.Large);
        var items = large.ItemsOf(BarKind.Header);
        Assert.Equal(5, items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            Assert.True(large.ItemFits(BarKind.Header, items[i], CellSize.Large, i), $"{items[i]}");
            Assert.Equal(bars.ItemsOf(BarKind.Header)[i].Id, items[i].Id);
        }
        // settling straight on Large gives the same as settling on Medium and converting
        Assert.Equal(items, PanelBars.StandardHeader.Settle(CellSize.Large).ItemsOf(BarKind.Header));
    }

    [Fact]
    public void Duplicate_finds_the_next_place_of_the_same_size()
    {
        var grid = new CardGrid([new("temp.tctl", 16, 3, 2, 2), new("temp.vrm", 0, 0, 2, 2)]);
        // after (16, 3) the scan wraps to the top-left: (0, 0) is taken, (2, 0) is free
        Assert.Equal((2, 0), grid.DuplicatePlace(0));
        var two = grid.Duplicate(0);
        Assert.Equal(new GridCard("temp.tctl", 2, 0, 2, 2), two.Cards[^1]);
        var full = new CardGrid([new("overview.fans", 0, 0, 18, 5)]);
        Assert.Null(full.DuplicatePlace(0));
        Assert.Same(full, full.Duplicate(0));
    }

    [Fact]
    public void A_separator_fills_with_a_group_in_order()
    {
        var grid = new CardGrid([]).Add(Separators.Horizontal, 0, 0, (18, 1)).AddInner(0, "fan.cpu", 3, 0);   // columns 4–6
        var fans = SensorCatalog.All.Where(d => d.Group == "Fans").Select(d => d.Id).ToList();
        var filled = grid.FillSeparator(0, fans).Cards[0];
        var inner = filled.Inner!;
        Assert.Equal("fan.cpu", inner[0].Content);                        // kept, not added twice
        Assert.Equal(1, inner.Count(r => r.Content == "fan.cpu"));
        Assert.All(inner, r => Assert.True(r.W >= 2 && r.H == 1));
        for (int i = 0; i < inner.Count; i++)
            for (int j = i + 1; j < inner.Count; j++) Assert.False(inner[i].Overlaps(inner[j]));
        Assert.Equal(fans.Where(f => inner.Any(r => r.Content == f)).ToList(), fans.Where(f => inner.Any(r => r.Content == f)).ToList());
        // the added ones run left to right in catalogue order
        var added = inner.Skip(1).ToList();
        Assert.Equal(added.OrderBy(r => r.Col).Select(r => r.Content), added.Select(r => r.Content));
        Assert.Equal(fans.Where(f => f != "fan.cpu").Take(added.Count), added.Select(r => r.Content));
        // full: nothing more fits (18 columns, readings of 2 or 3)
        Assert.False(Enumerable.Range(0, 17).Any(c => filled.InnerFree(c, 0) && filled.InnerFree(c + 1, 0)));
    }

    [Fact]
    public void Empty_space_fills_with_a_group_of_cards()
    {
        var grid = new CardGrid([new("overview.cpu", 0, 0, 6, 4), new("fan.cpu", 6, 0, 2, 2)]);
        var fans = SensorCatalog.All.Where(d => d.Group == "Fans").Select(d => d.Id).ToList();
        var filled = grid.FillWith(fans);
        Assert.Equal(1, filled.Cards.Count(c => c.Content == "fan.cpu"));   // already there: not added again
        var added = filled.Cards.Skip(2).ToList();
        Assert.Equal(fans.Where(f => f != "fan.cpu").Take(added.Count), added.Select(c => c.Content));
        for (int i = 0; i < filled.Cards.Count; i++) Assert.True(filled.Fits(filled.Cards[i], i), $"{filled.Cards[i]}");
        Assert.All(added, c => Assert.True(c.W >= 2 && c.H >= 1));
        // the first ones take their default 2×2 in the free cells right of the fan card
        Assert.Equal(new GridCard(fans.First(f => f != "fan.cpu"), 8, 0, 2, 2), added[0]);
        // a full grid takes nothing
        var full = new CardGrid([new("overview.fans", 0, 0, 18, 5)]);
        Assert.Same(full, full.FillWith(fans));
    }

    [Fact]
    public void A_layout_flips_left_right_and_top_bottom()
    {
        var grid = new CardGrid([
            new("overview.cpu", 0, 0, 8, 4, Inner: [new("temp.tctl", 6, 0, 2, 2)]),
            new(Separators.Horizontal, 0, 4, 18, 1, Inner: [new("sys.clock", 0, 0, 3, 1), new("sys.date", 3, 0, 3, 1)]),
            new("temp.vrm", 16, 0, 2, 2)]);
        var lr = grid.Flip(horizontal: true);
        Assert.Equal((10, 0), (lr.Cards[0].Col, lr.Cards[0].Row));
        Assert.Equal(grid.Cards[0].Inner, lr.Cards[0].Inner);                 // the head stays top-left
        Assert.Equal((0, 0), (lr.Cards[2].Col, lr.Cards[2].Row));
        Assert.Equal([new GridCard("sys.date", 12, 0, 3, 1), new GridCard("sys.clock", 15, 0, 3, 1)], lr.Cards[1].Inner);
        var tb = grid.Flip(horizontal: false);
        Assert.Equal((0, 1), (tb.Cards[0].Col, tb.Cards[0].Row));
        Assert.Equal((0, 0), (tb.Cards[1].Col, tb.Cards[1].Row));             // the separator goes to the top row
        Assert.Equal(grid.Cards[1].Inner, tb.Cards[1].Inner);                 // horizontal readings don't change order
        // flipping twice gives the layout back; every card still fits
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(grid.Cards), System.Text.Json.JsonSerializer.Serialize(lr.Flip(true).Cards));
        for (int i = 0; i < lr.Cards.Count; i++) Assert.True(lr.Fits(lr.Cards[i], i));
    }

    [Fact]
    public void Lines_sit_in_the_gaps_and_take_no_cell()
    {
        var grid = new CardGrid([new("temp.tctl", 0, 0, 2, 2)]).AddLine(true, 3, 1).AddLine(false, 17, 4);
        Assert.Equal([new GridLine(true, 2, 0, 18), new GridLine(false, 17, 0, 5)], grid.Lines);   // under row 2; left of the last column
        Assert.True(grid.Fits(new GridCard("temp.vrm", 2, 1, 2, 2)));                               // cards still go across a line
        Assert.Equal(new GridLine(true, 4, 3, 5), grid.SetLine(0, new GridLine(true, 4, 3, 5)).Lines![0]);
        Assert.Same(grid, grid.SetLine(0, new GridLine(true, 5, 0, 18)));                           // row 5 has no gap below
        Assert.Same(grid, grid.SetLine(0, new GridLine(true, 2, 15, 4)));                           // past the last column
        Assert.Single(grid.RemoveLine(0).Lines!);
        Assert.Null(grid.RemoveLine(0).RemoveLine(0).Lines);

        // flips, cell sizes and saving keep them
        var lr = grid.Flip(horizontal: true);
        Assert.Equal([new GridLine(true, 2, 0, 18), new GridLine(false, 1, 0, 5)], lr.Lines);
        var tb = grid.Flip(horizontal: false);
        Assert.Equal(new GridLine(true, 3, 0, 18), tb.Lines![0]);
        var large = grid.ConvertTo(CanvasGeometry.For(CellSize.Medium).Grid, CanvasGeometry.For(CellSize.Large).Grid);
        Assert.All(large.Lines!, l => Assert.True(l.Fits(large.Columns, large.Rows), $"{l}"));
        Assert.Equal(14, large.Lines![0].Length);                                                    // still the full width
        // a smaller grid moves lines inside it, or drops one with no gap left
        Assert.Equal(new GridLine(false, 9, 0, 3), grid.WithBounds(10, 3).Lines![1]);
        Assert.Single(grid.WithBounds(18, 1).Lines!);
    }

    // --- zone overview cards ---

    static GridCard ZoneCard() => new(CardCatalog.ZoneId, 2, 0, 10, 4,
        Inner: [new("overview.cpu", 0, 0, 8, 4, Inner: [new("temp.tctl", 6, 0, 2, 2)]), new("gpu1.fan", 8, 0, 2, 2), new("fan.aio", 8, 2, 2, 2)])
        { Name = "Mine" };

    static GridGeometry Surface(CellSize size) => CanvasGeometry.For(size, null).Grid;

    [Theory]
    [InlineData(CellSize.Large)]
    [InlineData(CellSize.Small)]
    public void A_zone_card_converts_with_its_cards_keeping_their_arrangement(CellSize size)
    {
        var grid = new CardGrid([ZoneCard()], 18, 5, CellSize.Medium);
        var converted = grid.ConvertTo(Surface(CellSize.Medium), Surface(size));
        var zone = Assert.Single(converted.Cards);
        Assert.True(zone.IsZone);
        Assert.Equal("Mine", zone.Name);
        Assert.Equal(zone.ZoneExtent, (zone.W, zone.H));
        Assert.True(converted.Fits(zone, 0));
        var inner = zone.Inner!;
        Assert.Equal(["overview.cpu", "gpu1.fan", "fan.aio"], inner.Select(c => c.Content));
        // the CPU card on the left, the fans in a column right of it, one above the other
        Assert.True(inner[1].Col >= inner[0].Col + inner[0].W && inner[2].Col == inner[1].Col && inner[2].Row > inner[1].Row);
        // the CPU card's placed reading comes out as it does for the card alone on the canvas
        var alone = new CardGrid([ZoneCard().Inner![0] with { Col = 2 }], 18, 5).ConvertTo(Surface(CellSize.Medium), Surface(size)).Cards[0];
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(alone with { Col = 0, Row = 0 }),
            System.Text.Json.JsonSerializer.Serialize(inner[0]));
        if (size == CellSize.Large) Assert.Equal("temp.tctl", Assert.Single(inner[0].Inner!).Content);
        Assert.All(inner, c => Assert.Equal(size, c.CellSize));
    }

    [Fact]
    public void A_zone_whose_cards_all_drop_is_removed_and_logged()
    {
        var log = new List<string>();
        // the drive overview is 3×7 cells whatever the cell size: it can't come out on Medium cells (5 rows)
        var zone = new GridCard(CardCatalog.ZoneId, 0, 1, 3, 7, Inner: [new("overview.drives", 0, 0, 3, 7)]) { Name = "Drives" };
        var converted = new CardGrid([zone], 30, 9, CellSize.ExtraSmall).ConvertTo(Surface(CellSize.ExtraSmall), Surface(CellSize.Medium), log.Add);
        Assert.Empty(converted.Cards);
        Assert.Contains(log, l => l.Contains("\"Drives\" holds no card"));
    }

    [Fact]
    public void Placing_a_saved_overview()
    {
        var saved = new GridCard(CardCatalog.ZoneId, 0, 0, 4, 2, Inner: [new("gpu1.load", 0, 0, 2, 2), new("gpu1.fan", 2, 0, 2, 1)]) { Name = "GPU 1" };
        var medium = new CardGrid([], 18, 5, CellSize.Medium);

        var same = medium.PlaceOverview(saved, CellSize.Medium, 3, 2);
        var placed = Assert.Single(same.Cards);
        Assert.Equal((3, 2, 4, 2, "GPU 1"), (placed.Col, placed.Row, placed.W, placed.H, placed.Name));

        var small = new CardGrid([], 23, 7, CellSize.Small).PlaceOverview(saved, CellSize.Medium, 0, 0);
        var onSmall = Assert.Single(small.Cards);
        Assert.Equal(CellSize.Small, onSmall.CellSize);
        Assert.True(onSmall.W > 4);                                   // more, smaller cells
        Assert.All(onSmall.Inner!, c => Assert.True(CardGrid.SizeFits(c.Content, c.W, c.H, CellSize.Small), c.ToString()));

        var full = new CardGrid([new("overview.cpu", 0, 0, 16, 5)], 18, 5, CellSize.Medium);
        Assert.Same(full, full.PlaceOverview(saved, CellSize.Medium, 16, 0));   // no room: unchanged
    }
}
