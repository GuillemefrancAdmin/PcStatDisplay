// Card layout model, settings round trip, placeholder geometry, bars and grid conversion.
using System.IO;
using System.Windows;
using PcStatDisplay.Hosting;
using PcStatDisplay.Layout;
using PcStatDisplay.Services;

namespace PcStatDisplay.Tests;

/// <summary>The card grid model (small ≈ 64 px cells, smallest card 2×1): default, fitting, adding, moving, resizing, loading.</summary>
public class CardGridTests
{
    static readonly CardGrid Two = new([new("temp.tctl", 0, 0, 2, 2), new("temp.vrm", 2, 0, 2, 2)]);

    [Fact]
    public void Default_is_three_full_overviews_with_three_line_cards_each()
    {
        var d = CardGrid.Default;
        Assert.Equal(12, d.Cards.Count);
        Assert.Equal((18, 5), (d.Columns, d.Rows));
        Assert.Equal(["overview.cpu", "overview.gpu1", "overview.gpu2"], d.Cards.Where(c => c.W == 6).Select(c => c.Content));
        Assert.All(d.Cards.Where(c => c.W == 6), c => Assert.Equal(4, c.H));
        Assert.All(d.Cards.Where(c => c.W == 2), c => Assert.Equal((4, 1), (c.Row, c.H)));
        Assert.All(d.Cards, c => Assert.True(d.InBounds(c)));
        Assert.Empty(d.FreeCells());
        for (int i = 0; i < d.Cards.Count; i++)
            Assert.True(d.Fits(d.Cards[i], i), $"card {i} overlaps");
    }

    [Fact]
    public void Fits_checks_bounds_overlap_and_the_smallest_card()
    {
        Assert.False(Two.Fits(new("x", 17, 0, 2, 1)));         // past the right edge
        Assert.False(Two.Fits(new("x", 0, 4, 2, 2)));          // past the bottom
        Assert.False(Two.Fits(new("x", 3, 0, 2, 1)));          // on temp.vrm
        Assert.False(Two.Fits(new("x", 6, 0, 1, 1)));          // smaller than 2×1
        Assert.True(Two.Fits(new("x", 2, 0, 2, 2), ignore: 1)); // temp.vrm itself, moving in place
        Assert.True(Two.Fits(new("x", 4, 0, 14, 5)));
    }

    [Fact]
    public void Adding_uses_the_default_size_when_it_fits()
    {
        var g = Two.Add("overview.cpu", 4, 0, (6, 4));
        Assert.Equal(new GridCard("overview.cpu", 4, 0, 6, 4), g.Cards[^1]);
    }

    [Fact]
    public void Adding_falls_back_to_the_largest_size_that_fits_and_never_below_2x1()
    {
        // only 4×3 free from column 0, row 2 (the temps above, a blocker at column 4)
        var g = new CardGrid([.. Two.Cards, new("temp.cpu", 4, 2, 2, 3)]).Add("overview.cpu", 0, 2, (6, 4));
        Assert.Equal(new GridCard("overview.cpu", 0, 2, 4, 3), g.Cards[^1]);
        Assert.Same(Two, Two.Add("fan.aio", 0, 0, (2, 2)));     // the cell is taken
        Assert.Same(Two, Two.Add("fan.aio", 17, 3, (2, 2)));    // last column: not even 2×1 fits
    }

    [Fact]
    public void Move_and_resize_refuse_overlaps_leaving_the_grid_and_too_small_sizes()
    {
        Assert.Same(Two, Two.Move(0, 2, 0));
        Assert.Same(Two, Two.Resize(0, 3, 2));
        Assert.Same(Two, Two.Move(0, 17, 0));
        Assert.Same(Two, Two.Resize(0, 1, 2));
        Assert.Equal((10, 3), (Two.Move(0, 10, 3).Cards[0].Col, Two.Move(0, 10, 3).Cards[0].Row));
        Assert.Equal((2, 5), (Two.Resize(1, 2, 5).Cards[1].W, Two.Resize(1, 2, 5).Cards[1].H));
    }

    [Fact]
    public void Show_keeps_place_and_size_and_remove_frees_the_cells()
    {
        Assert.Equal(new GridCard("fan.aio", 0, 0, 2, 2), Two.Show(0, "fan.aio").Cards[0]);
        var removed = Two.Remove(1);
        Assert.Single(removed.Cards);
        Assert.Contains((2, 0), removed.FreeCells());
        Assert.Equal(-1, removed.CardAt(3, 1));
        Assert.Equal(0, removed.CardAt(1, 1));
    }

    [Fact]
    public void Normalise_drops_unknown_outside_overlapping_and_too_small_cards()
    {
        var bad = new CardGrid(
        [
            new("temp.tctl", 0, 0, 4, 2), new("nope", 6, 0, 2, 1), new("temp.vrm", 17, 0, 2, 1), new("fan.aio", 2, 1, 2, 1),
            new("fan.cpu", 8, 0, 1, 1), new("fan.cpuopt", 10, 0, 2, 1),
        ]);
        var warnings = new List<string>();
        var g = bad.Normalise(CardCatalog.IsKnown, warnings.Add);
        Assert.Equal(["temp.tctl", "fan.cpuopt"], g.Cards.Select(c => c.Content));
        Assert.Equal(4, warnings.Count);
        Assert.Contains(warnings, w => w.Contains("unknown"));
        Assert.Contains(warnings, w => w.Contains("outside"));
        Assert.Contains(warnings, w => w.Contains("overlaps"));
    }
}

public class GridBoundsTests
{
    [Fact]
    public void A_smaller_grid_shrinks_cards_that_overhang_and_removes_those_that_cannot_keep_2x1()
    {
        var g = new CardGrid([new("overview.cpu", 0, 0, 6, 5), new("temp.tctl", 15, 0, 2, 2), new("temp.vrm", 8, 4, 2, 1)]);
        var warnings = new List<string>();
        var b = g.WithBounds(16, 4, warnings.Add);
        Assert.Equal((16, 4), (b.Columns, b.Rows));
        Assert.Equal([new GridCard("overview.cpu", 0, 0, 6, 4)], b.Cards);
        Assert.Equal(3, warnings.Count);   // shrunk; Tctl can't keep 2 columns; VRM's row is gone
    }
}

public class GridConversionTests
{
    [Fact]
    public void A_9x3_grid_is_converted_to_small_cells()
    {
        var coarse = new CardGrid([new("overview.cpu", 0, 0, 3, 2, ["temp.tctl"]), new("fan.aio", 0, 2, 1, 1), new("temp.vrm", 8, 2, 1, 1)]);
        var warnings = new List<string>();
        var g = coarse.ConvertFromCoarse(5, warnings.Add);
        Assert.Equal(new GridCard("overview.cpu", 0, 0, 6, 3), g.Cards[0] with { Slots = null });
        Assert.Equal(["temp.tctl"], g.Cards[0].Slots!);              // placeholder readings kept
        Assert.Equal(new GridCard("fan.aio", 0, 3, 2, 2), g.Cards[1]);
        Assert.Equal(new GridCard("temp.vrm", 16, 3, 2, 2), g.Cards[2]);
        Assert.Single(warnings);
        Assert.Equal(3, g.Normalise(CardCatalog.IsKnown).Cards.Count);   // all fit the 18 × 5 grid
    }

    [Fact]
    public void Conversion_scales_rows_to_the_grid()
    {
        var g = new CardGrid([new("overview.gpu1", 3, 0, 3, 3)]).ConvertFromCoarse(4);
        Assert.Equal(new GridCard("overview.gpu1", 6, 0, 6, 4), g.Cards[0]);
    }
}

public class InnerCardTests
{
    static readonly GridCard Cpu = new("overview.cpu", 0, 0, 9, 5);   // head 6×4: free area = columns 6–8 and row 4

    [Fact]
    public void The_free_area_is_the_cells_outside_the_head()
    {
        Assert.Equal((6, 4), Cpu.HeadSize);
        Assert.True(Cpu.HasInnerArea);
        Assert.False(Cpu.InnerFree(5, 3));
        Assert.True(Cpu.InnerFree(6, 0));
        Assert.True(Cpu.InnerFree(0, 4));
        Assert.False(new GridCard("overview.cpu", 0, 0, 6, 4).HasInnerArea);
        Assert.Null(new GridCard("temp.tctl", 0, 0, 4, 4).HeadSize);
    }

    [Fact]
    public void A_reading_is_placed_2x1_and_resized_like_a_card()
    {
        var g = new CardGrid([Cpu]).AddInner(0, "temp.tctl", 6, 0);
        Assert.Equal([new GridCard("temp.tctl", 6, 0, 2, 1)], g.Cards[0].Inner!);
        Assert.Equal(new GridCard("fan.aio", 7, 1, 2, 1), g.AddInner(0, "fan.aio", 8, 1).Cards[0].Inner![1]);   // last column: starts one to the left
        var big = g.ReframeInner(0, 0, 6, 0, 3, 3);
        Assert.Equal(new GridCard("temp.tctl", 6, 0, 3, 3), big.Cards[0].Inner![0]);
        Assert.Same(g, g.ReframeInner(0, 0, 5, 0, 3, 3));              // over the head: refused
        Assert.Same(g, g.ReframeInner(0, 0, 6, 0, 1, 1));              // smaller than 2×1: refused
        Assert.Same(g, g.AddInner(0, "fan.aio", 6, 0));                // taken
        Assert.Equal("fan.aio", g.SetInner(0, 0, "fan.aio").Cards[0].Inner![0].Content);
        Assert.Null(g.SetInner(0, 0, null).Cards[0].Inner);            // Empty removes it
    }

    [Fact]
    public void Readings_that_no_longer_fit_are_dropped_on_resize_or_content_change()
    {
        var g = new CardGrid([Cpu]).AddInner(0, "temp.tctl", 6, 0).AddInner(0, "fan.aio", 0, 4);
        Assert.Equal(["fan.aio"], g.Resize(0, 7, 5).Cards[0].Inner!.Select(c => c.Content));   // column 6 is now 1 wide
        Assert.Null(g.Show(0, "temp.vrm").Cards[0].Inner);
        Assert.Equal(2, g.Show(0, "overview.gpu1").Cards[0].Inner!.Count);
    }

    [Fact]
    public void Former_placeholder_blocks_become_placed_readings()
    {
        var old = new GridCard("overview.cpu", 0, 0, 8, 5, ["temp.vrm", null, "fan.aio", "no.such.reading"]);
        var warnings = new List<string>();
        var n = new CardGrid([old]).Normalise(CardCatalog.IsKnown, warnings.Add);
        Assert.Null(n.Cards[0].Slots);
        Assert.Equal([new GridCard("temp.vrm", 6, 0, 2, 2), new GridCard("fan.aio", 0, 4, 2, 1)], n.Cards[0].Inner!);
        Assert.Single(warnings, w => w.Contains("no.such.reading"));
    }
}

public class GridGeometryTests
{
    [Fact]
    public void Card_rectangles_cover_their_cells_and_gaps()
    {
        var g = GridGeometry.Standard;   // under a header bar
        Assert.Equal((18, 5), (g.Columns, g.Rows));
        var r = g.Rect(6, 0, 6, 4);
        Assert.Equal(10 + 6 * (g.CellW + 6), r.X, 3);
        Assert.Equal(52, r.Y, 3);
        Assert.Equal(1270, g.Rect(0, 0, 18, 5).Right, 3);
        Assert.Equal(394, g.Rect(0, 0, 18, 5).Bottom, 3);
    }

    [Fact]
    public void Cells_are_small_and_nearly_square()
    {
        Assert.InRange(GridGeometry.Standard.CellW, 62, 66);
        Assert.InRange(GridGeometry.Standard.CellH, 62, 66);
        Assert.True(GridGeometry.Standard.SpanW(2) >= 130, "a 2-column card is wide enough for a reading");
    }

    [Theory]
    [InlineData(10, 52, 0, 0)]
    [InlineData(500, 200, 7, 2)]
    [InlineData(-50, -50, 0, 0)]
    [InlineData(5000, 5000, 17, 4)]
    public void Cell_under_a_point_is_clamped_to_the_grid(double x, double y, int col, int row) =>
        Assert.Equal((col, row), GridGeometry.Standard.CellAt(new Point(x, y)));
}

public sealed class CardGridSettingsTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "PcStatDisplay.Tests." + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(_dir, "panel-settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Grid_round_trips_through_the_settings_file_with_its_version()
    {
        var grid = CardGrid.Default.Remove(0).Add("overview.fans", 0, 0, (6, 4));
        var bars = new PanelBars(true, false, SideBar.Right).AddItem(BarKind.Side, "temp.tctl", 2, CellSize.Medium);
        new PanelSettings(Locked: true, Grid: grid, Bars: bars).Save(FilePath);
        var loaded = PanelSettings.Load(FilePath);
        Assert.True(loaded.Locked);
        Assert.False(loaded.CoarseGrid);
        Assert.Equal(grid.Cards, loaded.Grid!.Cards);
        Assert.Equal((true, false, SideBar.Right), (loaded.Bars!.Header, loaded.Bars.Footer, loaded.Bars.Side));
        Assert.Equal([new BarReading("temp.tctl", 2, 2)], loaded.Bars.ItemsOf(BarKind.Side));
        var json = File.ReadAllText(FilePath);
        Assert.DoesNotContain("slots", json);   // only written when a card has some
        Assert.Contains("\"gridVersion\": 2", json);
    }

    [Fact]
    public void A_grid_without_a_version_is_marked_for_conversion()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, """{ "locked": true, "grid": { "cards": [ { "content": "overview.cpu", "col": 0, "row": 0, "w": 3, "h": 2 } ] } }""");
        var loaded = PanelSettings.Load(FilePath);
        Assert.True(loaded.CoarseGrid);
        Assert.Equal(new GridCard("overview.cpu", 0, 0, 3, 2), loaded.Grid!.Cards[0]);
    }

    [Fact]
    public void Placeholder_readings_round_trip_through_the_settings_file()
    {
        var grid = new CardGrid([new("overview.cpu", 0, 0, 8, 5)]).AddInner(0, "temp.tctl", 6, 0).AddInner(0, "fan.aio", 2, 4);
        new PanelSettings(Grid: grid).Save(FilePath);
        Assert.Equal(grid.Cards[0].Inner!, PanelSettings.Load(FilePath).Grid!.Cards[0].Inner!);
    }

    [Fact]
    public void A_preset_layout_from_the_previous_version_is_ignored_and_logged()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, """
            { "locked": true, "position": { "x": 5, "y": 7 },
              "layout": { "cards": 2, "order": ["Cpu", "Gpu1", "Gpu2"], "slots": { "Cpu": ["fan.aio"] } } }
            """);
        var loaded = PanelSettings.Load(FilePath);
        Assert.True(loaded.Locked);
        Assert.Equal(new SavedPoint(5, 7), loaded.Position);
        Assert.Null(loaded.Grid);
        lock (Log.Recent) Assert.Contains(Log.Recent, l => l.Contains("previous version"));
    }
}

/// <summary>How bars and grid share the surface, and the bars model.</summary>
public class CanvasGeometryTests
{
    [Theory]
    [InlineData(false, false, SideBar.None, 18, 5)]
    [InlineData(true, false, SideBar.None, 18, 4)]
    [InlineData(false, true, SideBar.None, 18, 4)]
    [InlineData(true, true, SideBar.None, 18, 3)]
    [InlineData(false, false, SideBar.Left, 16, 5)]
    [InlineData(true, true, SideBar.Right, 16, 3)]
    public void Grid_size_follows_the_bars(bool header, bool footer, SideBar side, int cols, int rows)
    {
        var c = BarLayout.For(new PanelBars(header, footer, side));
        Assert.Equal((cols, rows), (c.Grid.Columns, c.Grid.Rows));
        Assert.True(c.Grid.CellW >= CellSize.Medium.MinSide() && c.Grid.CellH >= CellSize.Medium.MinSide(), $"{c.Grid.CellW} × {c.Grid.CellH}");
        Assert.True(c.Grid.Area.Left >= 10 && c.Grid.Area.Right <= 1270 && c.Grid.Area.Top >= 0 && c.Grid.Area.Bottom <= 400);
        foreach (var bar in new[] { c.Header, c.Footer, c.Side })
            if (bar is { } b) Assert.False(b.IntersectsWith(c.Grid.Area) && Rect.Intersect(b, c.Grid.Area).Width > 0.5
                && Rect.Intersect(b, c.Grid.Area).Height > 0.5, $"bar {b} overlaps the grid");
    }

    [Fact]
    public void Bars_have_their_placeholders()
    {
        // the surface is one 18 × 5 grid of ≈ 64 × 73 px cells: the header is its top row, the footer its bottom row,
        // the vertical bar its first 2 columns between them, and every strip column is a placeholder
        var all = BarLayout.For(new PanelBars(true, true, SideBar.Left));
        var s = all.Surface;
        Assert.Equal((18, 5, 1), (s.Columns, s.Rows, all.StripRows));
        Assert.Equal(18, all.Slots(BarKind.Header).Count);
        Assert.Equal(18, all.Slots(BarKind.Footer).Count);
        Assert.Equal(3, all.Slots(BarKind.Side).Count);   // one placeholder per row between the strips
        Assert.Equal(5, BarLayout.For(new PanelBars(Side: SideBar.Right)).Slots(BarKind.Side).Count);
        Assert.Empty(BarLayout.For(PanelBars.None).Slots(BarKind.Header));
        Assert.Equal(s.Rect(0, 0, 18, 1), all.Header);
        Assert.Equal(s.Rect(0, 4, 18, 1), all.Footer);
        Assert.Equal(s.Rect(0, 1, 2, 3), all.Side);
        Assert.Equal(s.Rect(2, 1, 16, 3), all.Grid.Area);
        Assert.Equal(s.CellW, all.Grid.CellW, 3);
        Assert.Equal(s.CellH, all.Grid.CellH, 3);
        Assert.True(all.Header!.Value.Height >= CanvasGeometry.StripH);
    }

    [Fact]
    public void Bar_readings_survive_turning_the_bar_off()
    {
        var b = (PanelBars.None with { Footer = true }).AddItem(BarKind.Footer, "sys.clock", 6, CellSize.Medium);
        Assert.Equal([new BarReading("sys.clock", 6, 3)], b.ItemsOf(BarKind.Footer));
        var off = b with { Footer = false };
        Assert.False(off.IsOn(BarKind.Footer));
        Assert.Equal(0, (off with { Footer = true }).ItemAt(BarKind.Footer, 7));
    }

    [Fact]
    public void Vertical_bar_readings_cover_whole_rows_and_fit_when_a_strip_turns_on()
    {
        var b = new PanelBars(Side: SideBar.Left).AddItem(BarKind.Side, "temp.tctl", 3, CellSize.Medium);
        Assert.Equal([new BarReading("temp.tctl", 3, 2)], b.ItemsOf(BarKind.Side));   // rows 4–5 of 5
        Assert.Same(b, b.AddItem(BarKind.Side, "temp.vrm", 4, CellSize.Medium));          // covered
        // a header takes the top row: the grid (and the bar) has 4 rows, so the reading is shortened, then removed
        var log = new List<string>();
        Assert.Empty((b with { Header = true }).Fit(CellSize.Medium, log.Add).ItemsOf(BarKind.Side));
        Assert.Single(log);
        var top = new PanelBars(Side: SideBar.Left).AddItem(BarKind.Side, "temp.vrm", 2, CellSize.Medium).ReframeItem(BarKind.Side, 0, 2, 3, CellSize.Medium);
        Assert.Equal([new BarReading("temp.vrm", 2, 2)], (top with { Header = true }).Fit(CellSize.Medium).ItemsOf(BarKind.Side));
    }

    [Fact]
    public void Unknown_bar_readings_are_emptied()
    {
        var warnings = new List<string>();
        var b = new PanelBars(Header: true, HeaderSlots: ["sys.clock", "gone"]).Normalise(SensorCatalog.IsKnown, warnings.Add);
        Assert.Equal(["sys.clock", null], b.SlotsOf(BarKind.Header));
        Assert.Single(warnings);
        var items = new PanelBars(Header: true, HeaderItems: [new("sys.clock", 0, 3), new("gone", 3, 3), new("sys.date", 2, 3), new("sys.uptime", 17, 3)])
            .Normalise(SensorCatalog.IsKnown, warnings.Add);
        Assert.Equal([new BarReading("sys.clock", 0, 3)], items.ItemsOf(BarKind.Header));   // unknown, overlapping, past the end
        Assert.Equal(4, warnings.Count);
    }

    [Fact]
    public void The_standard_header_matches_the_former_header()
    {
        Assert.Equal(["sys.uptime", "net.down", "net.up", null, "sys.date", "sys.clock"], PanelBars.StandardHeader.SlotsOf(BarKind.Header));
        Assert.All(PanelBars.StandardHeader.SlotsOf(BarKind.Header).OfType<string>(), id => Assert.True(SensorCatalog.IsKnown(id), id));
    }
}

/// <summary>Resizing a card from its edges and corners: snapping to cell lines, minimum 2×1, clamping.</summary>
public class GridResizeTests
{
    static readonly GridGeometry G = GridGeometry.Standard;   // 18 × 5 under a header bar
    static readonly GridCard Card = new("temp.tctl", 5, 2, 2, 2);

    /// <summary>A point on the line between columns (or rows) <paramref name="line"/>, nudged a little.</summary>
    static double X(int line, double nudge = 3) => G.Area.X + line * (G.CellW + GridGeometry.Gap) - GridGeometry.Gap / 2 + nudge;
    static double Y(int line, double nudge = 3) => G.Area.Y + line * (G.CellH + GridGeometry.Gap) - GridGeometry.Gap / 2 + nudge;

    [Fact]
    public void The_right_edge_snaps_to_the_nearest_column_line() =>
        Assert.Equal(Card with { W = 4 }, G.Resize(Card, ResizeEdge.Right, new Point(X(9) - 20, 0)));

    [Fact]
    public void The_top_left_corner_moves_the_card()
    {
        var r = G.Resize(Card, ResizeEdge.Left | ResizeEdge.Top, new Point(X(4), Y(1)));
        Assert.Equal(Card with { Col = 4, Row = 1, W = 3, H = 3 }, r);
    }

    [Fact]
    public void A_card_never_gets_smaller_than_2x1()
    {
        Assert.Equal(Card with { Col = 5, W = 2 }, G.Resize(Card, ResizeEdge.Left, new Point(X(9), 0)));
        Assert.Equal(Card with { H = 1 }, G.Resize(Card, ResizeEdge.Bottom, new Point(0, Y(0))));
    }

    [Fact]
    public void Edges_stay_inside_the_grid()
    {
        Assert.Equal(Card with { W = 13 }, G.Resize(Card, ResizeEdge.Right, new Point(5000, 0)));
        Assert.Equal(Card with { Row = 0, H = 4 }, G.Resize(Card, ResizeEdge.Top, new Point(0, -500)));
    }

    [Fact]
    public void Reframe_moves_and_resizes_only_where_it_fits()
    {
        var grid = new CardGrid([Card, new("temp.vrm", 9, 2, 2, 2)]);
        Assert.Equal(new GridCard("temp.tctl", 4, 1, 4, 3), grid.Reframe(0, 4, 1, 4, 3).Cards[0]);
        Assert.Same(grid, grid.Reframe(0, 5, 2, 5, 2));   // would cover temp.vrm
    }
}

public class HeadStatTests
{
    [Fact]
    public void Head_stats_default_to_the_card_readings()
    {
        var cpu = new GridCard("overview.cpu", 0, 0, 6, 4);
        Assert.Equal(["temp.cpu", "cpu.power", "ram.used"], Enumerable.Range(0, 3).Select(cpu.HeadAt));
        Assert.Equal(5, HeadStats.Count("overview.gpu2"));
        Assert.Equal(0, HeadStats.Count("temp.tctl"));
    }

    [Fact]
    public void SetHead_chooses_a_reading_and_the_default_clears_it()
    {
        var grid = new CardGrid([new("overview.gpu1", 0, 0, 6, 4)]).SetHead(0, 3, "fan.aio");
        Assert.Equal("fan.aio", grid.Cards[0].HeadAt(3));
        Assert.Equal("gpu1.power", grid.Cards[0].HeadAt(2));
        Assert.Same(grid, grid.SetHead(0, 5, "fan.aio"));        // no such stat
        Assert.Null(grid.SetHead(0, 3, "gpu1.limit").Cards[0].Head);   // back to the default: nothing stored
        Assert.Null(grid.Show(0, "overview.gpu2").Cards[0].Head);      // another content: defaults again
        Assert.Equal(HeadStats.Cleared, grid.SetHead(0, 0, HeadStats.Cleared).Cards[0].HeadAt(0));   // emptied
    }

    [Fact]
    public void Head_choices_round_trip_and_unknown_readings_fall_back()
    {
        var grid = new CardGrid([new("overview.cpu", 0, 0, 6, 4, null, ["fan.aio", "", "nope"])]);
        var json = System.Text.Json.JsonSerializer.Serialize(grid);
        var back = System.Text.Json.JsonSerializer.Deserialize<CardGrid>(json)!;
        Assert.Equal("fan.aio", back.Cards[0].HeadAt(0));
        var warnings = new List<string>();
        var clean = back.Normalise(id => CardCatalog.Find(id) is not null, warnings.Add);
        Assert.Equal("ram.used", clean.Cards[0].HeadAt(2));
        Assert.Equal(HeadStats.Cleared, clean.Cards[0].HeadAt(1));    // an emptied stat stays empty
        Assert.Contains(warnings, x => x.Contains("head stat 3"));
    }

    // --- zone overview cards ---

    /// <summary>A GPU 1 load tile (2×2) and a GPU 1 fan line (2×1) side by side, as a zone card at column 4, row 1.</summary>
    static GridCard Zone(int col = 4, int row = 1, string name = "GPU 1 cooling") =>
        new(CardCatalog.ZoneId, col, row, 4, 2, Inner: [new("gpu1.load", 0, 0, 2, 2), new("gpu1.fan", 2, 0, 2, 1)]) { Name = name };

    static string Json(object o) => System.Text.Json.JsonSerializer.Serialize(o);

    [Fact]
    public void A_zone_card_fits_only_at_its_cards_extent()
    {
        var grid = new CardGrid([Zone()]);
        Assert.True(grid.Fits(grid.Cards[0], 0));
        Assert.Same(grid, grid.Resize(0, 6, 2));                    // no resizing
        Assert.Same(grid, grid.Reframe(0, 4, 1, 4, 3));
        Assert.False(grid.InBounds(Zone() with { W = 3 }));
        Assert.False(grid.InBounds(Zone() with { Inner = null }));
    }

    [Fact]
    public void Normalising_drops_bad_cards_in_a_zone_and_fits_it_to_the_rest()
    {
        var warnings = new List<string>();
        var raw = Zone() with
        {
            W = 6, H = 3,
            Inner =
            [
                new("gpu1.load", 0, 0, 2, 2), new("gpu1.fan", 2, 0, 2, 1),
                new("fan.aio", 3, 0, 2, 1),          // overlaps the fan
                new("temp.cpu", 4, 2, 4, 1),         // past the zone's right edge
                new("nope", 0, 2, 2, 1),             // unknown
                new(Separators.Horizontal, 2, 1, 2, 1),
            ],
        };
        var n = new CardGrid([raw]).Normalise(CardCatalog.IsKnown, warnings.Add);
        var zone = Assert.Single(n.Cards);
        Assert.Equal(["gpu1.load", "gpu1.fan"], zone.Inner!.Select(c => c.Content));
        Assert.Equal((4, 1, 4, 2), (zone.Col, zone.Row, zone.W, zone.H));   // fitted to what is left
        Assert.Equal(4, warnings.Count(w => w.Contains("in \"zone\"")));
    }

    [Fact]
    public void An_empty_zone_is_removed_and_logged()
    {
        var warnings = new List<string>();
        var n = new CardGrid([Zone() with { Inner = [new("nope", 0, 0, 2, 1)] }]).Normalise(CardCatalog.IsKnown, warnings.Add);
        Assert.Empty(n.Cards);
        Assert.Contains(warnings, w => w.Contains("holds no card; removed"));
    }

    [Fact]
    public void A_zone_grows_to_whole_cards()
    {
        var grid = new CardGrid([new("temp.tctl", 3, 0, 2, 2), new("temp.vrm", 1, 1, 2, 2), new("fan.aio", 10, 0, 2, 1),
            new(Separators.Horizontal, 0, 4, 18, 1)]);
        Assert.Equal((3, 0, 2, 2), grid.ZoneFor(3, 0, 1, 1));          // tctl partly covered: grown to take it
        Assert.Equal((0, 0, 5, 3), grid.ZoneFor(0, 0, 4, 1));          // tctl, then vrm under the grown zone: grown twice
        Assert.Null(grid.ZoneFor(0, 4, 3, 1));                         // only the separator
        Assert.Null(grid.ZoneFor(13, 0, 3, 3));                        // free cells only
        Assert.Equal([0, 1], grid.CardsIn((0, 0, 5, 3)));
    }

    [Fact]
    public void Group_then_ungroup_gives_back_the_same_cards()
    {
        var tile = new GridCard("gpu1.load", 4, 1, 2, 2)
        {
            Labels = new Dictionary<string, string> { ["Load"] = "Busy" }, Gauge = GaugeShape.Ring, ShowMax = true, ShowTotal = true,
            Max = 90, Plain = true,
        };
        var cpu = new GridCard("overview.cpu", 0, 0, 8, 5, Head: ["temp.tctl"], Inner: [new("temp.vrm", 6, 0, 2, 2)]);
        var text = new GridCard(CardCatalog.TextCardId, 6, 1, 2, 1) { Text = "Hi" };
        var grid = new CardGrid([new("fan.aio", 10, 0, 2, 1), tile, text]);

        var zone = grid.ZoneFor(4, 1, 3, 1)!.Value;
        var grouped = grid.Group(zone, "GPU 1");
        Assert.Equal(2, grouped.Cards.Count);
        var z = grouped.Cards[1];
        Assert.Equal((CardCatalog.ZoneId, "GPU 1", 4, 1, 4, 2), (z.Content, z.Name, z.Col, z.Row, z.W, z.H));
        Assert.Equal(Json(new[] { tile with { Col = 0, Row = 0 }, text with { Col = 2, Row = 0 } }), Json(z.Inner!));

        var back = grouped.Ungroup(1);
        Assert.Equal(Json(grid.Cards.OrderBy(c => c.Col)), Json(back.Cards.OrderBy(c => c.Col)));

        // an overview card keeps its head stats and placed readings
        var withCpu = new CardGrid([cpu]).Group((0, 0, 1, 1), "CPU");
        Assert.Equal(Json(cpu), Json(withCpu.Cards[0].Inner![0]));
        Assert.Same(grid, grid.Group((14, 0, 2, 2), "none"));         // no card
    }

    [Fact]
    public void Group_refuses_a_zone_with_a_separator_across_it()
    {
        var grid = new CardGrid([new("temp.tctl", 0, 0, 2, 2), new(Separators.Vertical, 2, 0, 1, 5), new("temp.vrm", 3, 0, 2, 2)]);
        Assert.Same(grid, grid.Group(grid.ZoneFor(0, 0, 5, 1)!.Value, "x"));
    }

    [Fact]
    public void Rename_changes_only_a_zone_card()
    {
        var grid = new CardGrid([Zone(), new("fan.aio", 10, 0, 2, 1)]);
        Assert.Equal("Thermals strip", grid.Rename(0, "  Thermals strip ").Cards[0].Name);
        Assert.Same(grid, grid.Rename(0, " "));
        Assert.Same(grid, grid.Rename(1, "x"));
    }

    [Fact]
    public void Zone_cards_move_duplicate_go_plain_flip_and_are_removed_whole()
    {
        var grid = new CardGrid([Zone()]);
        var moved = grid.Move(0, 7, 2);
        Assert.Equal((7, 2), (moved.Cards[0].Col, moved.Cards[0].Row));
        Assert.Equal(Json(grid.Cards[0].Inner!), Json(moved.Cards[0].Inner!));
        Assert.Same(grid, grid.Move(0, 15, 0));                        // past the edge

        var dup = grid.Duplicate(0);
        Assert.Equal(2, dup.Cards.Count);
        Assert.Equal(Json(dup.Cards[0].Inner!), Json(dup.Cards[1].Inner!));
        Assert.Equal("GPU 1 cooling", dup.Cards[1].Name);

        Assert.True(grid.SetPlain(0, true).Cards[0].Plain);
        Assert.Empty(grid.Remove(0).Cards);

        var flipped = grid.Flip(horizontal: true).Cards[0];
        Assert.Equal((18 - 4 - 4, 1), (flipped.Col, flipped.Row));     // mirrored place
        Assert.Equal(Json(grid.Cards[0].Inner!), Json(flipped.Inner!));  // arrangement kept

        Assert.DoesNotContain(grid.FillWith([CardCatalog.ZoneId, "fan.aio"]).Cards.Skip(1), c => c.IsZone);
    }

    [Fact]
    public void A_zone_card_is_never_shrunk_to_fit()
    {
        var warnings = new List<string>();
        var bounded = new CardGrid([Zone(col: 14)]).WithBounds(17, 5, warnings.Add);
        Assert.Empty(bounded.Cards);
        Assert.Contains(warnings, w => w.Contains("no longer fits"));
    }
}
