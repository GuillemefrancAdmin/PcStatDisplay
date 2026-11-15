using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PcStatDisplay.Controls;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Tests;

/// <summary>Renders the vector controls off-screen and checks colours at known pixels.</summary>
public class ControlRenderTests
{
    static void Sta(Action action)
    {
        Exception? error = null;
        var t = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        });
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        t.Join();
        if (error is not null) throw new Xunit.Sdk.XunitException(error.ToString());
    }

    static RenderTargetBitmap Render(FrameworkElement e, int w, int h)
    {
        e.Measure(new Size(w, h));
        e.Arrange(new Rect(0, 0, w, h));
        e.UpdateLayout();
        var bmp = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(e);
        return bmp;
    }

    static Color Pixel(BitmapSource bmp, int x, int y)
    {
        var px = new byte[4];
        bmp.CopyPixels(new Int32Rect(x, y, 1, 1), px, 4, 0);
        return Color.FromRgb(px[2], px[1], px[0]);
    }

    static void AssertColor(Color expected, Color actual, string what, int tol = 24) =>
        Assert.True(Math.Abs(expected.R - actual.R) <= tol && Math.Abs(expected.G - actual.G) <= tol && Math.Abs(expected.B - actual.B) <= tol,
            $"{what}: expected {expected}, got {actual}");

    /// <summary>Pixel on the ring centre line at a fraction of the 270° sweep (64 px gauge: centre 32, radius 23.1).</summary>
    static (int x, int y) RingPoint(double frac)
    {
        double a = (135 + 270 * frac) * Math.PI / 180;
        return ((int)Math.Round(32 + 23.1 * Math.Cos(a)), (int)Math.Round(32 + 23.1 * Math.Sin(a)));
    }

    [Theory]
    [InlineData(0, "dim")]
    [InlineData(37, "accent")]
    [InlineData(80, "warn1")]
    [InlineData(93, "hot")]
    [InlineData(100, "hot")]
    public void Ring_fill_colour_follows_value(double value, string colour) => Sta(() =>
    {
        var bmp = Render(new RingGauge { Value = value, Accent = Palette.Cpu }, 64, 64);
        var expected = colour switch { "dim" => Palette.Dim, "warn1" => Palette.Warn1, "hot" => Palette.Hot, _ => Palette.Cpu };

        // Middle of the filled part (or of the track when empty), then just past the fill end, which must be track.
        var (x, y) = RingPoint(value == 0 ? 0.5 : value / 100 / 2);
        AssertColor(expected, Pixel(bmp, x, y), $"fill at {value}%");
        if (value is > 0 and < 90)
        {
            var (tx, ty) = RingPoint(value / 100 + 0.15);
            AssertColor(Palette.Dim, Pixel(bmp, tx, ty), $"track after {value}%");
        }
    });

    [Fact]
    public void Ring_peak_tick_sits_at_peak_angle() => Sta(() =>
    {
        var bmp = Render(new RingGauge { Value = 10, Peak = 96, Accent = Palette.Cpu }, 64, 64);
        var (x, y) = RingPoint(0.96);
        AssertColor(Colors.White, Pixel(bmp, x, y), "peak tick at 96%", tol: 40);
        var (fx, fy) = RingPoint(0.05);
        AssertColor(Palette.Cpu, Pixel(bmp, fx, fy), "fill still at 10%");
    });

    [Theory]
    [InlineData(46, "accent")]
    [InlineData(85, "warn1")]
    [InlineData(91, "warn2")]
    [InlineData(97, "hot")]
    public void Bar_fill_colour_follows_limits(double value, string colour) => Sta(() =>
    {
        var bar = new MeterBar { Width = 200, Value = value, Limit1 = 80, Limit2 = 90, Limit3 = 95, Accent = Palette.Mem };
        var host = new Canvas { Width = 200, Height = 12, Background = Brushes.Black };
        host.Children.Add(bar);
        Canvas.SetTop(bar, 3);
        var bmp = Render(host, 200, 12);
        var expected = colour switch { "warn1" => Palette.Warn1, "warn2" => Palette.Warn2, "hot" => Palette.Hot, _ => Palette.Mem };

        int end = (int)(200 * value / 100);
        AssertColor(expected, Pixel(bmp, end - 3, 6), $"bar fill at {value}%");
        if (value < 97) AssertColor(Palette.Dim, Pixel(bmp, end + 3, 6), $"track after {value}%");
    });

    [Fact]
    public void Bar_peak_line_extends_3px_beyond_bar() => Sta(() =>
    {
        var bar = new MeterBar { Width = 200, Value = 46, Peak = 61, Limit1 = 80, Limit2 = 90, Limit3 = 95, Accent = Palette.Mem };
        var host = new Canvas { Width = 200, Height = 12, Background = Brushes.Black };
        host.Children.Add(bar);
        Canvas.SetTop(bar, 3);
        var bmp = Render(host, 200, 12);

        int px = (int)Math.Round((200 - 3) * 0.61) + 1;   // middle of the 3 px white line
        AssertColor(Colors.White, Pixel(bmp, px, 0), "peak line top (3 px above)");
        AssertColor(Colors.White, Pixel(bmp, px, 11), "peak line bottom (3 px below)");
        AssertColor(Colors.White, Pixel(bmp, px, 6), "peak line across the bar");
    });

    [Fact]
    public void Fan_bar_keeps_accent_above_maximum() => Sta(() =>
    {
        var fan = new StatTile { Width = 171, Def = PcStatDisplay.Layout.SensorCatalog.Find("fan.cpu"), Snapshot = new() { FanCpu = 3000 } };
        var bmp = Render(fan, 171, 92);
        AssertColor(Palette.Cpu, Pixel(bmp, 160, 82), "fan bar end");
    });

    [Fact]
    public void Missing_value_draws_empty_gauge_and_bar() => Sta(() =>
    {
        var g = Render(new RingGauge { Value = null, Accent = Palette.Cpu }, 64, 64);
        var (x, y) = RingPoint(0.02);
        AssertColor(Palette.Dim, Pixel(g, x, y), "empty ring");

        var b = Render(new MeterBar { Width = 100, Value = null, Accent = Palette.Mem }, 100, 6);
        AssertColor(Palette.Dim, Pixel(b, 2, 3), "empty bar");
    });

    /// <summary>Visual check sheet (gauges 0/37/80/93/100 % with a 96 % peak; bars 46/85/91/97 % with a peak line).</summary>
    [Fact]
    public void Write_contact_sheet() => Sta(() =>
    {
        var canvas = new Canvas { Width = 420, Height = 250, Background = new SolidColorBrush(Palette.Card) };
        double[] loads = [0, 37, 80, 93, 100];
        for (int i = 0; i < loads.Length; i++)
        {
            var g = new RingGauge { Value = loads[i], Peak = 96, Accent = Palette.Cpu };
            Canvas.SetLeft(g, 10 + i * 80);
            Canvas.SetTop(g, 8);
            canvas.Children.Add(g);
        }
        double[] bars = [46, 85, 91, 97];
        for (int i = 0; i < bars.Length; i++)
        {
            var b = new MeterBar { Width = 380, Value = bars[i], Peak = 98, Limit1 = 80, Limit2 = 90, Limit3 = 95, Accent = Palette.Mem };
            Canvas.SetLeft(b, 10);
            Canvas.SetTop(b, 90 + i * 14);
            canvas.Children.Add(b);
        }
        // a secondary card and an empty placeholder (edit mode), side by side
        var tile = new StatTile { Width = 200, Def = PcStatDisplay.Layout.SensorCatalog.Find("temp.tctl"), Snapshot = new() { CpuTctl = 58 } };
        Canvas.SetLeft(tile, 10);
        Canvas.SetTop(tile, 150);
        canvas.Children.Add(tile);
        var placeholder = new FreeCell { Width = 200, Height = 109 };
        Canvas.SetLeft(placeholder, 210);
        Canvas.SetTop(placeholder, 150);
        canvas.Children.Add(placeholder);
        var bmp = Render(canvas, 420, 250);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        string path = Path.Combine(Path.GetTempPath(), "pcstat-controls.png");
        using (var fs = File.Create(path)) png.Save(fs);
        Assert.True(File.Exists(path));
    });

    [Fact]
    public void Identify_card_scales_to_its_window() => Sta(() =>
    {
        // Half size, as on a monitor too small for 560×240: the Viewbox scales the whole card.
        var bmp = Render(PcStatDisplay.Hosting.IdentifyOverlay.Card(2, "EK271 GD · 2560×1440"), 280, 120);
        AssertColor(Palette.Card, Pixel(bmp, 12, 60), "card background");
        AssertColor(Palette.CardEdge, Pixel(bmp, 140, 0), "card edge");
        var px = new byte[280 * 120 * 4];
        bmp.CopyPixels(px, 280 * 4, 0);
        int bright = 0;
        for (int i = 0; i < px.Length; i += 4)
            if (px[i] > 220 && px[i + 1] > 220 && px[i + 2] > 220) bright++;
        Assert.True(bright > 150, $"the number is drawn in the text colour ({bright} bright pixels)");

        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(Path.Combine(Path.GetTempPath(), "pcstat-identify.png"));
        png.Save(fs);
    });

    /// <summary>Runs the dispatcher for a while, so timers fire.</summary>
    static void Pump(TimeSpan time)
    {
        var frame = new System.Windows.Threading.DispatcherFrame();
        var stop = new System.Windows.Threading.DispatcherTimer { Interval = time };
        stop.Tick += (_, _) => { stop.Stop(); frame.Continue = false; };
        stop.Start();
        System.Windows.Threading.Dispatcher.PushFrame(frame);
    }

    [Fact]
    public void Identify_again_keeps_one_set_and_restarts_the_time() => Sta(() =>
    {
        // Real windows, shown briefly on every monitor. 1 s instead of 10 s.
        int monitors = PcStatDisplay.Hosting.MonitorPlacement.Monitors().Count;
        var identifier = new PcStatDisplay.Hosting.MonitorIdentifier(TimeSpan.FromSeconds(1));
        identifier.Show();
        Assert.Equal(monitors, identifier.Count);
        Pump(TimeSpan.FromMilliseconds(700));
        identifier.Show();
        Assert.Equal(monitors, identifier.Count);
        Pump(TimeSpan.FromMilliseconds(700));   // 1.4 s after the first Show, 0.7 s after the second
        Assert.Equal(monitors, identifier.Count);
        Pump(TimeSpan.FromMilliseconds(600));
        Assert.Equal(0, identifier.Count);
        System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
    });
}
