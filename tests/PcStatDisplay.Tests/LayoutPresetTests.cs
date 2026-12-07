using PcStatDisplay.Layout;
using Xunit;

namespace PcStatDisplay.Tests;

public class LayoutPresetTests
{
    public static TheoryData<string> Ids()
    {
        var data = new TheoryData<string>();
        foreach (var p in LayoutPresets.All) data.Add(p.Id);
        return data;
    }

    static LayoutPreset Preset(string id) => LayoutPresets.All.Single(p => p.Id == id);

    [Fact]
    public void There_are_thirteen_presets_in_order_with_unique_ids_and_names()
    {
        Assert.Equal(["Gaming", "Streaming", "AI server", "Rendering", "Overclocking", "Thermals", "Storage", "Downloads", "Desk clock", "Dashboard", "Local AI", "Full stats", "Workstation"],
            LayoutPresets.All.Select(p => p.Name));
        Assert.Equal(13, LayoutPresets.All.Select(p => p.Id).Distinct().Count());
        Assert.All(LayoutPresets.All, p => Assert.False(string.IsNullOrWhiteSpace(p.Tooltip)));
    }

    [Theory, MemberData(nameof(Ids))]
    public void A_preset_fits_the_grid_it_was_written_for_exactly(string id)
    {
        var p = Preset(id);
        var g = p.IsNative ? p.AuthoredOn : BarLayout.AuthoredGrid(p.Bars);
        if (p.IsNative)   // unchanged on its own cells (no margin)
            Assert.Equal(System.Text.Json.JsonSerializer.Serialize(p.Grid), System.Text.Json.JsonSerializer.Serialize(p.On(p.Grid.CellSize)));
        Assert.Equal((g.Columns, g.Rows), (p.Grid.Columns, p.Grid.Rows));
        var warnings = new List<string>();
        var bounded = p.Grid.WithBounds(g, warnings.Add);
        Assert.Empty(warnings);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(p.Grid.Cards), System.Text.Json.JsonSerializer.Serialize(bounded.Cards));
        for (int i = 0; i < p.Grid.Cards.Count; i++) Assert.True(p.Grid.Fits(p.Grid.Cards[i], i), $"{p.Grid.Cards[i]} doesn't fit");
    }

    [Theory, MemberData(nameof(Ids))]
    public void A_preset_uses_only_known_contents_and_readings(string id)
    {
        var p = Preset(id);
        var warnings = new List<string>();
        var n = p.Grid.Normalise(CardCatalog.IsKnown, warnings.Add);
        p.Bars.Normalise(SensorCatalog.IsKnown, warnings.Add);
        Assert.Empty(warnings);
        Assert.Equal(p.Grid.Cards.Count, n.Cards.Count);
        for (int i = 0; i < p.Grid.Cards.Count; i++)
            Assert.Equal(p.Grid.Cards[i].Inner?.Count ?? 0, n.Cards[i].Inner?.Count ?? 0);   // every placed reading fits its card
        foreach (var kind in new[] { BarKind.Header, BarKind.Footer })
        {
            Assert.True(p.Bars.SlotsOf(kind).Count <= 6, $"too many {kind} readings");
            // every reading keeps its place in the strip on Medium cells
            Assert.Equal(p.Bars.SlotsOf(kind).Count(x => x is not null), p.Bars.Settle(CellSize.Medium).ItemsOf(kind).Count);
        }
    }

    [Theory, MemberData(nameof(Ids))]
    public void A_preset_converts_to_every_cell_size(string id)
    {
        var p = Preset(id);
        foreach (var size in CellSizes.All)
        {
            var g = CanvasGeometry.For(size).Grid;
            var grid = p.On(size);
            Assert.Equal((g.Columns, g.Rows, size), (grid.Columns, grid.Rows, grid.CellSize));
            Assert.NotEmpty(grid.Cards);
            if (p.IsNative)   // a native preset's separators: kept where they still fit between the converted cards
                {
                int separators = p.Grid.Cards.Count(c => c.IsSeparator);   // Full stats has none
                Assert.InRange(grid.Cards.Count(c => c.IsSeparator), size == p.Grid.CellSize ? separators : Math.Min(1, separators), separators);
            }
            else
                Assert.Equal((p.Bars.Header ? 1 : 0) + (p.Bars.Footer ? 1 : 0) + (p.Bars.Side != SideBar.None ? 1 : 0), grid.Cards.Count(c => c.IsSeparator));
            for (int i = 0; i < grid.Cards.Count; i++)
            {
                var c = grid.Cards[i];
                Assert.True(CardCatalog.IsKnown(c.Content), c.Content);
                Assert.True(grid.Fits(c, i), $"{size}: {c} doesn't fit");
                var inner = c.Inner ?? [];
                for (int k = 0; k < inner.Count; k++) Assert.True(c.InnerFits(inner[k], k), $"{size}: {inner[k]} in {c}");
            }
            Assert.Equal(grid.Cards, grid.WithBounds(g).Cards);   // nothing left to shrink or drop
        }
    }

    [Fact]
    public void Full_stats_shows_every_reading_but_the_cores_once_on_every_cell()
    {
        var p = Preset("full-stats");
        Assert.True(p.IsNative);
        Assert.Equal((CellSize.ExtraSmall, 30, 9), (p.Grid.CellSize, p.Grid.Columns, p.Grid.Rows));
        Assert.Empty(p.Grid.FreeCells());
        Assert.DoesNotContain(p.Grid.Cards, c => c.IsSeparator);

        // what the cards show: their own reading, the readings placed in them, and the overviews' head stats
        var shown = new List<string>();
        foreach (var c in p.Grid.Cards)
        {
            if (SensorCatalog.IsKnown(c.Content)) shown.Add(c.Content);
            shown.AddRange((c.Inner ?? []).Select(r => r.Content));
            if (CardCatalog.Find(c.Content) is { Kind: CardKind.Cpu or CardKind.Gpu1 or CardKind.Gpu2 } o)
            {
                var variant = o.VariantFor(c.W, c.H, p.Grid.CellSize).Name;
                shown.Add(o.Kind switch { CardKind.Cpu => "cpu.load", CardKind.Gpu1 => "gpu1.load", _ => "gpu2.load" });
                shown.AddRange(GridCard.ShownHeadStats(o.Kind, variant).Select(i => c.HeadAt(i)!));
            }
        }
        Assert.Equal(shown.Count, shown.Distinct().Count());   // each once
        var expected = SensorCatalog.All.Select(d => d.Id).Where(id => !id.StartsWith("cpu.core")).Order();
        Assert.Equal(expected, shown.Order());
        // Tctl, Board and VRM inside the CPU card
        var cpu = p.Grid.Cards.Single(c => c.Content == "overview.cpu");
        Assert.Superset(new HashSet<string> { "temp.tctl", "temp.board", "temp.vrm" }, cpu.Inner!.Select(r => r.Content).ToHashSet());
    }

    [Fact]
    public void Workstation_uses_every_cell_on_extra_small_with_rings_for_cpu_and_both_gpus()
    {
        var p = LayoutPresets.All.Single(x => x.Id == "workstation");
        var grid = p.On(CellSize.ExtraSmall);
        Assert.Empty(grid.FreeCells());
        Assert.Equal(grid.Cards.Count, grid.Cards.Select(c => c.Content).Distinct().Count());   // each reading once
        foreach (var ring in new[] { "cpu.load", "ram.used", "gpu1.load", "gpu1.vram", "gpu2.load", "gpu2.vram" })
            Assert.Equal(GaugeShape.Ring, grid.Cards.Single(c => c.Content == ring).Gauge);
        Assert.Equal(5, grid.Lines!.Count);
    }
}
