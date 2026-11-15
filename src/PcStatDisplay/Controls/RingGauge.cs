using System.Windows;
using System.Windows.Media;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// Load gauge: a 270° ring (from 135°, clockwise) with round caps whose fill grows continuously with the value,
/// the value centred, a "%" label under it, and a white peak tick across the ring.
/// Geometry scales with the size g: box inset 10·g/100, stroke round(8·g/100). The value sits a little above the
/// centre and the unit label right under it, in the ring's bottom opening.
/// </summary>
public class RingGauge : FrameworkElement
{
    const double StartAngle = 135, Sweep = 270;

    public static readonly DependencyProperty ValueProperty = Register(nameof(Value), typeof(double?), null);
    public static readonly DependencyProperty PeakProperty = Register(nameof(Peak), typeof(double?), null);
    public static readonly DependencyProperty MaximumProperty = Register(nameof(Maximum), typeof(double), 100.0);
    public static readonly DependencyProperty AccentProperty = Register(nameof(Accent), typeof(Color), Palette.Cpu);
    public static readonly DependencyProperty UnitLabelProperty = Register(nameof(UnitLabel), typeof(string), "%");
    public static readonly DependencyProperty ValueFontSizeProperty = Register(nameof(ValueFontSize), typeof(double), Text.Pt(18));
    public static readonly DependencyProperty UnitPtProperty = Register(nameof(UnitPt), typeof(double), 10.0);

    static DependencyProperty Register(string name, Type type, object? def) =>
        DependencyProperty.Register(name, type, typeof(RingGauge), new FrameworkPropertyMetadata(def, FrameworkPropertyMetadataOptions.AffectsRender));

    public double? Value { get => (double?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double? Peak { get => (double?)GetValue(PeakProperty); set => SetValue(PeakProperty, value); }
    public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
    public Color Accent { get => (Color)GetValue(AccentProperty); set => SetValue(AccentProperty, value); }
    public string UnitLabel { get => (string)GetValue(UnitLabelProperty); set => SetValue(UnitLabelProperty, value); }
    public double ValueFontSize { get => (double)GetValue(ValueFontSizeProperty); set => SetValue(ValueFontSizeProperty, value); }
    public double UnitPt { get => (double)GetValue(UnitPtProperty); set => SetValue(UnitPtProperty, value); }

    public RingGauge()
    {
        Width = Height = 64;
        SnapsToDevicePixels = true;
    }

    double Fraction(double? v) => v is { } x && double.IsFinite(x) && Maximum > 0 ? Math.Clamp(x / Maximum, 0, 1) : 0;

    protected override void OnRender(DrawingContext dc)
    {
        double g = Math.Min(ActualWidth, ActualHeight);
        double k = g / 100;
        double inset = 10 * k;
        double stroke = Math.Round(8 * k);
        double radius = (g - 2 * inset) / 2 - stroke / 2;
        var c = new Point(g / 2, g / 2);

        var track = new Pen(new SolidColorBrush(Palette.Dim), stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawGeometry(null, track, Arc(c, radius, StartAngle, Sweep));

        double frac = Fraction(Value);
        if (frac > 0)
        {
            var colour = Thresholds.GaugeFill(frac, Accent);
            var arc = Arc(c, radius, StartAngle, Sweep * frac);
            // Soft glow: two wider, faint strokes of the fill colour under the fill.
            foreach (var (width, alpha) in new[] { (stroke * 2.0, (byte)28), (stroke * 1.45, (byte)56) })
                dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(alpha, colour.R, colour.G, colour.B)), width)
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, arc);
            var fill = new Pen(new SolidColorBrush(colour), stroke) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            dc.DrawGeometry(null, fill, arc);
        }

        double peak = Fraction(Peak);
        if (peak > 0)
        {
            double ang = StartAngle + Sweep * peak;
            Point p1 = Polar(c, radius - stroke / 2 - 3, ang), p2 = Polar(c, radius + stroke / 2 + 2, ang);
            dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), 5), p1, p2);
            dc.DrawLine(new Pen(Brushes.White, 3), p1, p2);
        }

        var text = new SolidColorBrush(Palette.Text);
        var value = Text.Make(this, Format.Number(Value), Text.Num, ValueFontSize, true, text, FontStretches.SemiCondensed);
        var unit = Text.Make(this, UnitLabel, Text.Num, Text.Pt(UnitPt), false, new SolidColorBrush(Palette.Muted), FontStretches.SemiCondensed);
        // Value and unit form one block centred on the ring: from the value's cap top to the unit's baseline, with a
        // 4 px gap between the value's baseline and the unit's cap top (caps ≈ 0.72 em in Bahnschrift).
        const double Cap = 0.72, Gap = 4;
        double valueCap = Cap * ValueFontSize, unitCap = Cap * Text.Pt(UnitPt);
        double blockTop = c.Y - (valueCap + Gap + unitCap) / 2;
        double valueTop = Math.Round(blockTop - (value.Baseline - valueCap));
        double unitTop = Math.Round(blockTop + valueCap + Gap - (unit.Baseline - unitCap));
        dc.DrawText(value, new Point(Math.Round(c.X - value.Width / 2), valueTop));
        dc.DrawText(unit, new Point(Math.Round(c.X - unit.WidthIncludingTrailingWhitespace / 2), unitTop));
    }

    static Point Polar(Point c, double r, double angleDeg)
    {
        double a = angleDeg * Math.PI / 180;
        return new Point(c.X + r * Math.Cos(a), c.Y + r * Math.Sin(a));
    }

    static StreamGeometry Arc(Point c, double r, double start, double sweep)
    {
        var geo = new StreamGeometry();
        using (var ctx = geo.Open())
        {
            ctx.BeginFigure(Polar(c, r, start), false, false);
            // A zero-length arc still needs a segment so the round caps draw a dot.
            ctx.ArcTo(Polar(c, r, start + Math.Max(sweep, 0.01)), new Size(r, r), 0, sweep > 180, SweepDirection.Clockwise, true, false);
        }
        geo.Freeze();
        return geo;
    }
}
