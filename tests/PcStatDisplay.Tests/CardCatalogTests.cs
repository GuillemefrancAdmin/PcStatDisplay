using PcStatDisplay.Layout;

namespace PcStatDisplay.Tests;

/// <summary>Card contents: overviews plus every single reading, each with variants chosen by size.</summary>
public class CardCatalogTests
{
    [Fact]
    public void Ids_are_unique_and_every_single_reading_is_kept()
    {
        var ids = CardCatalog.All.Select(c => c.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(SensorCatalog.All, d => Assert.True(CardCatalog.IsKnown(d.Id), d.Id));
        Assert.Equal(["overview.cpu", "overview.gpu1", "overview.gpu2", "overview.fans", "overview.storage", "overview.drives", "overview.network", "text"],
            CardCatalog.All.Where(c => c.Group == CardCatalog.OverviewGroup).Select(c => c.Id));
    }

    [Fact]
    public void Every_content_has_a_2x1_variant_and_variants_grow()
    {
        foreach (var c in CardCatalog.All.Where(c => c.Kind != CardKind.Separator))
        {
            Assert.Equal((2, 1), (c.Variants[0].MinW, c.Variants[0].MinH));
            // the Medium-sized variants grow; a temperature's pixel-sized strip and mini (two shapes, either may be larger)
            // come first and are both drawn smaller than its line
            var sized = c.Variants.Where(v => v.PxW == 0).ToList();
            for (int i = 1; i < sized.Count; i++)
                Assert.True(sized[i].MinW * sized[i].MinH > sized[i - 1].MinW * sized[i - 1].MinH, c.Id);
            double Area(CardVariant v) => v.Design.W * v.Design.H;
            Assert.All(c.Variants.TakeWhile(v => v.PxW > 0), v => Assert.True(Area(v) < Area(sized[0]), $"{c.Id} {v.Name}"));
            Assert.True(c.DefaultSize.W >= GridGeometry.Standard.MinCard.W && c.DefaultSize.H >= GridGeometry.Standard.MinCard.H
                && c.DefaultSize.W <= GridGeometry.DefaultColumns && (c.Kind == CardKind.DriveOverview || c.DefaultSize.H <= GridGeometry.DefaultRows), c.Id);
        }
    }

    [Fact]
    public void Default_sizes()
    {
        Assert.Equal((6, 4), CardCatalog.Find("overview.cpu")!.DefaultSize);
        Assert.Equal((8, 4), CardCatalog.Find("overview.fans")!.DefaultSize);
        Assert.Equal((8, 4), CardCatalog.Find("overview.storage")!.DefaultSize);
        Assert.Equal((4, 2), CardCatalog.Find("overview.network")!.DefaultSize);
        Assert.Equal((2, 2), CardCatalog.Find("temp.tctl")!.DefaultSize);
    }

    [Theory]
    [InlineData(2, 1, "line")]
    [InlineData(2, 2, "load")]
    [InlineData(3, 5, "load")]
    [InlineData(4, 2, "load+temp")]
    [InlineData(4, 3, "gauge")]
    [InlineData(5, 5, "gauge")]
    [InlineData(6, 4, "head")]
    [InlineData(18, 5, "head")]
    public void Overview_variant_follows_size(int w, int h, string expected) =>
        Assert.Equal(expected, CardCatalog.Find("overview.cpu")!.VariantFor(w, h).Name);

    [Fact]
    public void Percentages_become_gauges_when_big_and_other_readings_stay_tiles()
    {
        Assert.Equal("line", CardCatalog.Find("cpu.load")!.VariantFor(2, 1).Name);
        Assert.Equal("tile", CardCatalog.Find("cpu.load")!.VariantFor(3, 2).Name);
        Assert.Equal("gauge", CardCatalog.Find("cpu.load")!.VariantFor(4, 3).Name);
        Assert.Equal("tile", CardCatalog.Find("temp.tctl")!.VariantFor(6, 5).Name);
    }

    [Fact]
    public void Groups_list_known_readings()
    {
        foreach (var c in CardCatalog.All.Where(c => c.Kind == CardKind.Group))
        {
            Assert.NotEmpty(c.Items!);
            Assert.All(c.Items!, id => Assert.True(SensorCatalog.IsKnown(id), id));
        }
        Assert.Equal(7, CardCatalog.Find("overview.fans")!.Items!.Count);
    }

    [Fact]
    public void The_zone_content_is_known_but_in_no_menu_group()
    {
        var zone = CardCatalog.Find(CardCatalog.ZoneId);
        Assert.NotNull(zone);
        Assert.Equal(CardKind.Zone, zone!.Kind);
        Assert.Single(zone.Variants);
        Assert.DoesNotContain(zone.Group, CardCatalog.Groups);
        Assert.DoesNotContain(CardCatalog.Groups, g => CardCatalog.All.Any(c => c.Group == g && c.Kind == CardKind.Zone));
    }
}
