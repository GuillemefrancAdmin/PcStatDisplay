using System.Windows;
using System.Windows.Media;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// Horizontal bar over a DIM track. The fill is the accent colour below Limit1, then yellow / orange (≥ Limit2) /
/// red (≥ Limit3); with no limits it never changes colour (fan bars). An optional peak line (3 px white over a
/// 5 px dark outline) extends 3 px above and below the bar.
/// </summary>
public class MeterBar : FrameworkElement
{
    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), typeof(double?), null);
    public static readonly DependencyProperty PeakProperty = Register(nameof(Peak), typeof(double?), null);
    public static readonly DependencyProperty MaximumProperty = Register(nameof(Maximum), typeof(double), 100.0);
    public static readonly DependencyProperty Limit1Property = Register(nameof(Limit1), typeof(double?), null);
    public static readonly DependencyProperty Limit2Property = Register(nameof(Limit2), typeof(double?), null);
    public static readonly DependencyProperty Limit3Property = Register(nameof(Limit3), typeof(double?), null);
    public static readonly DependencyProperty AccentProperty = Register(nameof(Accent), typeof(Color), Palette.Mem);

    static DependencyProperty Register(string name, Type type, object? def) =>
        DependencyProperty.Register(name, type, typeof(MeterBar), new FrameworkPropertyMetadata(def, FrameworkPropertyMetadataOptions.AffectsRender));

    public double? Value { get => (double?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    /// <summary>Peak in the same units as Value; null hides the line.</summary>
    public double? Peak { get => (double?)GetValue(PeakProperty); set => SetValue(PeakProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public double? Limit1 { get => (double?)GetValue(Limit1Property); set => SetValue(Limit1Property, value); }
    public double? Limit2 { get => (double?)GetValue(Limit2Property); set => SetValue(Limit2Property, value); }
    public double? Limit3 { get => (double?)GetValue(Limit3Property); set => SetValue(Limit3Property, value); }
    public Color Accent { get => (Color)GetValue(AccentProperty); set => SetValue(AccentProperty, value); }

    public MeterBar()
    {
        Height = 8;
        SnapsToDevicePixels = true;
    }

    double Fraction(double? v) => v is { } x && double.IsFinite(x) && Maximum > 0 ? Math.Clamp(x / Maximum, 0, 1) : 0;

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight, r = h / 2;
        // Pill-shaped track; the fill is clipped to it, so its left end is round and its right end follows the value.
        var track = new RectangleGeometry(new Rect(0, 0, w, h), r, r);
        dc.DrawGeometry(new SolidColorBrush(Palette.Dim), null, track);

        if (Value is { } v && double.IsFinite(v) && Fraction(v) > 0)
        {
            var fill = new SolidColorBrush(Thresholds.BarFill(v, Accent, Limit1, Limit2, Limit3));
            dc.PushClip(track);
            dc.DrawRoundedRectangle(fill, null, new Rect(0, 0, Math.Max(w * Fraction(v), h), h), r, r);
            dc.Pop();
        }

        double peak = Fraction(Peak);
        if (peak > 0)
        {
            // 3 px white line at round((w - 3)·frac) over a 5 px dark outline, 3 px beyond the bar above and below
            double px = Math.Round((w - 3) * peak);
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), null, new Rect(px - 1, -3, 5, h + 6));
            dc.DrawRectangle(Brushes.White, null, new Rect(px, -3, 3, h + 6));
        }
    }
}
