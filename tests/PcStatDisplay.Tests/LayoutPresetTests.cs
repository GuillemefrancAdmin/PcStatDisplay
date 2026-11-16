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
    public void There_are_eleven_presets_in_order_with_unique_ids_and_names()
    {
        Assert.Equal(["Gaming", "Streaming", "AI server", "Rendering", "Overclocking", "Thermals", "Storage", "Downloads", "Desk clock", "Dashboard", "Local AI"],
            LayoutPresets.All.Select(p => p.Name));
        Assert.Equal(11, LayoutPresets.All.Select(p => p.Id).Distinct().Count());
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
                Assert.InRange(grid.Cards.Count(c => c.IsSeparator), size == p.Grid.CellSize ? p.Grid.Cards.Count(c => c.IsSeparator) : 1, p.Grid.Cards.Count(c => c.IsSeparator));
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
}
