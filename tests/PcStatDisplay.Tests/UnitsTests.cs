// Temperatures in °C or °F (Canvas ▸ Temperatures in °F).
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using PcStatDisplay.Controls;
using PcStatDisplay.Hosting;
using PcStatDisplay.Layout;
using PcStatDisplay.Theme;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay.Tests;

/// <summary>The unit switch is panel-wide (<see cref="Units.Fahrenheit"/>): these tests don't run alongside others.</summary>
[CollectionDefinition("Units", DisableParallelization = true)]
public sealed class UnitsCollection;

[Collection("Units")]
public sealed class UnitsTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "PcStatDisplay.Tests." + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(_dir, "panel-settings.json");

    public void Dispose()
    {
        Units.Fahrenheit = false;
        Units.Megabits = false;
        Display.ShowPeaks = true;
        Display.Clock24h = false;
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Temperatures_convert_and_other_readings_stay()
    {
        Units.Fahrenheit = false;
        Assert.Equal((50.0, "°C"), Units.Shown(50, "°C"));
        Assert.Equal("105°C", Format.Temp(105));
        Units.Fahrenheit = true;
        Assert.Equal((122.0, "°F"), Units.Shown(50, "°C"));
        Assert.Equal((1500.0, " rpm"), Units.Shown(1500, " rpm"));
        Assert.Equal("221°F", Format.Temp(105));
        Assert.Equal("--°F", Format.Temp(null));
        Assert.Equal("212", Format.ByKind(100, "tempnum"));
        Units.Fahrenheit = false;
    }

    static string Texts(DependencyObject root)
    {
        var all = new List<string>();
        void Walk(DependencyObject d)
        {
            if (d is TextBlock tb) all.Add(tb.Inlines.Count > 0 ? string.Concat(tb.Inlines.OfType<Run>().Select(r => r.Text)) : tb.Text);
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); i++) Walk(System.Windows.Media.VisualTreeHelper.GetChild(d, i));
        }
        Walk(root);
        return string.Join(" | ", all);
    }

    [Fact]
    public void The_menu_switches_every_temperature_and_is_saved() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 0, 0, 2, 2), new("overview.cpu", 2, 0, 6, 4)])).Save(FilePath);
        var w = new MainWindow(settingsPath: FilePath);
        w.Panel.DataContext = new MainViewModel();
        void Refresh()
        {
            w.Panel.Measure(new Size(1280, 400));
            w.Panel.Arrange(new Rect(0, 0, 1280, 400));
            w.Panel.UpdateLayout();
        }
        Refresh();
        Assert.Contains("°C", Texts(w.Panel));
        Assert.DoesNotContain("°F", Texts(w.Panel));

        var item = w.CanvasMenuFor(null).Items.OfType<MenuItem>().Single(i => (string)i.Header == "Temperatures in °F");
        Assert.True(item.IsEnabled);
        item.IsChecked = true;
        Refresh();
        Assert.True(Units.Fahrenheit);
        Assert.Contains("°F", Texts(w.Panel));      // the Tctl tile and the CPU card's temperature
        Assert.DoesNotContain("°C", Texts(w.Panel));
        Assert.True(PanelSettings.Load(FilePath).Fahrenheit);   // saved at once, without locking

        // a restart keeps °F; locked, the item still works (a display setting, not the layout)
        w.Close();
        Units.Fahrenheit = false;
        var again = new MainWindow(settingsPath: FilePath);
        Assert.True(Units.Fahrenheit);
        again.Close();
    });

    [Fact]
    public void Peak_markers_can_be_hidden_and_the_choice_is_saved() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 6, 4)])).Save(FilePath);
        var w = new MainWindow(settingsPath: FilePath);
        w.Panel.DataContext = new MainViewModel();
        void Layout()
        {
            w.Panel.Measure(new Size(1280, 400));
            w.Panel.Arrange(new Rect(0, 0, 1280, 400));
            w.Panel.UpdateLayout();
        }
        RingGauge Gauge() { Layout(); return Descendants(w.Panel).OfType<RingGauge>().Single(); }
        MeterBar Bar() { Layout(); return Descendants(w.Panel).OfType<MeterBar>().Single(); }
        Assert.True(System.Windows.Data.BindingOperations.IsDataBound(Gauge(), RingGauge.PeakProperty));
        Assert.True(System.Windows.Data.BindingOperations.IsDataBound(Bar(), MeterBar.PeakProperty));

        var item = w.CanvasMenuFor(null).Items.OfType<MenuItem>().Single(i => (string)i.Header == "Show peak markers");
        Assert.True(item.IsChecked);
        item.IsChecked = false;
        Assert.False(Display.ShowPeaks);
        Assert.False(System.Windows.Data.BindingOperations.IsDataBound(Gauge(), RingGauge.PeakProperty));
        Assert.Null(Gauge().Peak);
        Assert.Null(Bar().Peak);
        Assert.True(PanelSettings.Load(FilePath).HidePeaks);
        w.Close();

        Display.ShowPeaks = true;
        var again = new MainWindow(settingsPath: FilePath);
        Assert.False(Display.ShowPeaks);   // kept after a restart
        Assert.False(again.CanvasMenuFor(null).Items.OfType<MenuItem>().Single(i => (string)i.Header == "Show peak markers").IsChecked);
        again.Close();
    });

    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var d in Descendants(child)) yield return d;
        }
    }

    [Fact]
    public void The_clock_can_show_24_hours() => TestUi.Run(() =>
    {
        var afternoon = new DateTime(2026, 12, 31, 13, 5, 9);
        Assert.Equal("1:05:09 PM", Display.Clock(afternoon));
        var w = new MainWindow(settingsPath: FilePath);
        var vm = new MainViewModel();
        w.Panel.DataContext = vm;
        var item = w.CanvasMenuFor(null).Items.OfType<MenuItem>().Single(i => (string)i.Header == "24-hour clock");
        Assert.False(item.IsChecked);
        item.IsChecked = true;
        Assert.True(Display.Clock24h);
        Assert.Equal("13:05:09", Display.Clock(afternoon));
        vm.ApplyClock(afternoon, TimeSpan.FromHours(1));
        Assert.Equal("13:05:09", vm.TimeText);
        Assert.True(PanelSettings.Load(FilePath).Clock24h);
        w.Close();
        Display.Clock24h = false;
        new MainWindow(settingsPath: FilePath).Close();
        Assert.True(Display.Clock24h);   // kept after a restart
    });

    [Fact]
    public void Network_speeds_can_show_in_megabits() => TestUi.Run(() =>
    {
        Assert.Equal((1250.0, " KB/s"), Units.Shown(1250, " KB/s"));
        new PanelSettings(Grid: new CardGrid([new("net.down", 0, 0, 2, 1), new("net.up", 2, 0, 2, 2)])).Save(FilePath);
        var w = new MainWindow(settingsPath: FilePath);
        w.Panel.DataContext = new MainViewModel();
        void Layout()
        {
            w.Panel.Measure(new Size(1280, 400));
            w.Panel.Arrange(new Rect(0, 0, 1280, 400));
            w.Panel.UpdateLayout();
        }
        Layout();
        Assert.Contains("KB/s", Texts(w.Panel));
        w.CanvasMenuFor(null).Items.OfType<MenuItem>().Single(i => (string)i.Header == "Network in Mbit/s").IsChecked = true;
        Layout();
        Assert.True(Units.Megabits);
        Assert.Equal((10.0, " Mbit/s"), Units.Shown(1250, " KB/s"));       // 1250 KB/s = 10 Mbit/s
        Assert.Equal((5.0, " MB/s"), Units.Shown(5, " MB/s"));              // drive rates stay in MB/s
        Assert.Contains("Mbit/s", Texts(w.Panel));
        Assert.DoesNotContain("KB/s", Texts(w.Panel));
        Assert.True(PanelSettings.Load(FilePath).NetMegabits);
        w.Close();
        Units.Megabits = false;
        new MainWindow(settingsPath: FilePath).Close();
        Assert.True(Units.Megabits);   // kept after a restart
    });
}
