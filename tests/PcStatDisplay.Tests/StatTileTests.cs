using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using PcStatDisplay.Controls;
using PcStatDisplay.Layout;
using PcStatDisplay.Models;

namespace PcStatDisplay.Tests;

/// <summary>Secondary card fit rules: nothing is cut off, values stay readable.</summary>
public class StatTileTests
{
    static void Sta(Action action)
    {
        Exception? error = null;
        var t = new Thread(() => { try { action(); } catch (Exception ex) { error = ex; } });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (error is not null) throw new Xunit.Sdk.XunitException(error.ToString());
    }

    static StatTile Layout(StatTile tile, double width)
    {
        tile.Width = width;
        tile.Measure(new Size(width, StatTile.TileHeight));
        tile.Arrange(new Rect(0, 0, width, StatTile.TileHeight));
        tile.UpdateLayout();
        return tile;
    }

    static TextBlock[] Blocks(StatTile t) => t.Children.OfType<TextBlock>().ToArray();

    static double Width(TextBlock tb)
    {
        string text = tb.Inlines.Count > 0 ? string.Concat(tb.Inlines.OfType<Run>().Select(r => r.Text)) : tb.Text;
        var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch), tb.FontSize, Brushes.White, null, TextFormattingMode.Display, 1.0);
        int at = 0;
        foreach (var r in tb.Inlines.OfType<Run>()) { ft.SetFontSize(r.FontSize, at, r.Text.Length); at += r.Text.Length; }
        return ft.WidthIncludingTrailingWhitespace;
    }

    [Fact]
    public void A_short_value_stays_full_size_with_its_unit() => Sta(() =>
    {
        var t = Layout(new StatTile { Def = SensorCatalog.Find("fan.aio"), Snapshot = new() { FanAio = 2950 } }, 133);
        var value = Blocks(t)[2];
        Assert.Equal(40, value.FontSize);
        Assert.Equal("main", value.Tag);
        Assert.Equal("2950 rpm", string.Concat(value.Inlines.OfType<Run>().Select(r => r.Text)));
    });

    [Fact]
    public void A_long_value_moves_its_unit_up_then_shrinks_but_never_below_28px() => Sta(() =>
    {
        var t = Layout(new StatTile { Def = SensorCatalog.Find("net.down"), Snapshot = new() { NetDownKBs = 125000 } }, 130);
        var (name, nameUnit, value) = (Blocks(t)[0], Blocks(t)[1], Blocks(t)[2]);
        Assert.Equal("KB/s", nameUnit.Text);
        Assert.Equal(Visibility.Visible, nameUnit.Visibility);
        Assert.InRange(value.FontSize, 28, 40);
        Assert.True(Width(value) <= 130 - 12 + 0.5, $"value is {Width(value):0} px wide");
        Assert.True(Width(name) + Width(nameUnit) <= 130 - 12 + 0.5, "name and unit share the name line");
    });

    [Fact]
    public void A_long_model_name_wraps_to_two_lines() => Sta(() =>
    {
        var t = Layout(new StatTile { Def = SensorCatalog.Find("lmstudio.model"), TextValue = "qwen3-coder-30b-a3b-instruct-2507  ·  Q8_K_XL" }, 140);
        var value = Blocks(t)[2];
        Assert.Equal(TextWrapping.Wrap, value.TextWrapping);
        Assert.Equal(TextTrimming.CharacterEllipsis, value.TextTrimming);
        Assert.Equal(24, value.FontSize);
        Assert.InRange(value.ActualHeight, 25, 58);   // two lines at most
    });

    [Fact]
    public void A_missing_reading_shows_dashes_and_an_empty_bar() => Sta(() =>
    {
        var t = Layout(new StatTile { Def = SensorCatalog.Find("ram.used"), Snapshot = PanelSnapshot.Empty }, 133);
        Assert.StartsWith("--", string.Concat(Blocks(t)[2].Inlines.OfType<Run>().Select(r => r.Text)));
        Assert.Null(t.Children.OfType<MeterBar>().Single().Value);
    });

    [Fact]
    public void Every_card_fits_the_narrowest_placeholder_with_worst_case_values() => Sta(() =>
    {
        var gpu = new GpuReading(100, 110, 110, 450, 100, 16384, 9999);
        var drive = new DriveReading(100, 9999, 9999.9, 9999.9, 105);
        var s = new PanelSnapshot
        {
            CpuLoad = 100, CpuTemp = 105, CpuTctl = 105, CpuPower = 300, BoardTemp = 105, VrmTemp = 105, MemoryUsedMb = 65536,
            Gpu1 = gpu, Gpu2 = gpu, Drive1 = drive, Drive2 = drive, NetDownKBs = 125000, NetUpKBs = 125000,
            FanAio = 9999, FanCpu = 9999, FanCpuOpt = 9999, FanChassis3 = 9999, FanChassis5 = 9999,
        };
        foreach (var def in SensorCatalog.All)
        {
            var t = Layout(new StatTile { Def = def, Snapshot = s, TextValue = def.Id == "sys.uptime" ? "12d 23:59:59" : new string('m', 60) }, 130);
            var (name, nameUnit, value) = (Blocks(t)[0], Blocks(t)[1], Blocks(t)[2]);
            double nameLine = Width(name) + (nameUnit.Visibility == Visibility.Visible ? Width(nameUnit) + 6 : 0);
            Assert.True(nameLine <= 118.5, $"{def.Id}: name line is {nameLine:0} px");
            if (value.TextWrapping == TextWrapping.NoWrap)
            {
                Assert.True(Width(value) <= 118.5, $"{def.Id}: value is {Width(value):0} px");
                Assert.True(value.FontSize >= 28, $"{def.Id}: value is {value.FontSize} px");
            }
        }
    });
}

