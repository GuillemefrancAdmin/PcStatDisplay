using System.Reflection;
using PcStatDisplay.Layout;
using PcStatDisplay.Models;

namespace PcStatDisplay.Tests;

/// <summary>The secondary card catalogue: every reading the panel receives can be placed.</summary>
public class SensorCatalogTests
{
    [Fact]
    public void Ids_are_unique_and_known()
    {
        var ids = SensorCatalog.All.Select(d => d.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(ids, id => Assert.True(SensorCatalog.IsKnown(id)));
        Assert.False(SensorCatalog.IsKnown("nope"));
    }

    [Fact]
    public void Every_group_has_cards_and_every_card_has_a_listed_group()
    {
        Assert.All(SensorCatalog.Groups, g => Assert.Contains(SensorCatalog.All, d => d.Group == g));
        Assert.All(SensorCatalog.All, d => Assert.Contains(d.Group, SensorCatalog.Groups));
    }

    [Fact]
    public void Each_card_reads_a_number_or_a_text()
    {
        Assert.All(SensorCatalog.All, d => Assert.True(d.IsText ^ d.Value is not null, d.Id));
    }

    [Fact]
    public void The_default_grid_uses_only_catalogue_cards()
    {
        Assert.All(CardGrid.Default.Cards, c => Assert.True(CardCatalog.IsKnown(c.Content), c.Content));
    }

    static readonly double Sentinel = 12345.678;

    static IEnumerable<PropertyInfo> Readings(Type t) =>
        t.GetProperties().Where(p => p.PropertyType == typeof(double?) && p.CanWrite);

    /// <summary>Sets one reading to a sentinel and checks some card shows it, for every reading in the snapshot.</summary>
    [Fact]
    public void Every_snapshot_reading_has_a_card()
    {
        var missing = new List<string>();
        void Check(string what, PanelSnapshot s)
        {
            if (!SensorCatalog.All.Any(d => d.Value?.Invoke(s) == Sentinel)) missing.Add(what);
        }

        foreach (var p in Readings(typeof(PanelSnapshot)))
        {
            var s = new PanelSnapshot();
            p.SetValue(s, Sentinel);
            Check(p.Name, s);
        }
        foreach (var p in Readings(typeof(GpuReading)))
        {
            var r = new GpuReading();
            p.SetValue(r, Sentinel);
            Check("Gpu1." + p.Name, new PanelSnapshot { Gpu1 = r });
            Check("Gpu2." + p.Name, new PanelSnapshot { Gpu2 = r });
        }
        foreach (var p in Readings(typeof(DriveReading)))
        {
            var r = new DriveReading();
            p.SetValue(r, Sentinel);
            Check("Drive1." + p.Name, new PanelSnapshot { Drive1 = r });
            Check("Drive2." + p.Name, new PanelSnapshot { Drive2 = r });
        }
        Assert.True(missing.Count == 0, "No card for: " + string.Join(", ", missing));
    }
}
