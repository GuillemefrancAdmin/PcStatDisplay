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

    public static readonly DependencyProperty WarnProperty = Register(nameof(Warn), typeof(bool), true);

    /// <summary>True: the fill turns yellow then red near the maximum (loads). False: it keeps the accent (memory).</summary>
    public bool Warn { get => (bool)GetValue(WarnProperty); set => SetValue(WarnProperty, value); }

    public static readonly DependencyProperty ShowTextProperty = Register(nameof(ShowText), typeof(bool), true);

    /// <summary>False: only the ring (or bar), no value or label in it (the value is shown beside it).</summary>
    public bool ShowText { get => (bool)GetValue(ShowTextProperty); set => SetValue(ShowTextProperty, value); }

    public static readonly DependencyProperty MaxLabelProperty = Register(nameof(MaxLabel), typeof(string), null);

    /// <summary>
    /// The maximum, drawn like a scale mark at the gauge's end (24 px, muted): under the arc's end, right-aligned to its
    /// cap; under the bar's right end. Null: none. The element should be <see cref="HeightWithMax"/> tall to hold it.
    /// </summary>
    public string? MaxLabel { get => (string?)GetValue(MaxLabelProperty); set => SetValue(MaxLabelProperty, value); }

    /// <summary>The maximum label's size, and its line height.</summary>
    public const double MaxLabelSize = 24, MaxLabelLine = 29;

    /// <summary>Where the maximum label's top goes for a gauge of size <paramref name="g"/>.</summary>
    static double MaxLabelTop(double g, Layout.GaugeShape shape)
    {
        double k = g / 100;
        if (shape == Layout.GaugeShape.Bar) return Math.Round(g * 0.70) + Math.Max(8, Math.Round(14 * k)) + 2;
        double stroke = Math.Round(8 * k), radius = (g - 20 * k) / 2 - stroke / 2;
        return g / 2 + radius * Math.Sin(Math.PI / 4) + stroke / 2 + 2;
    }

    /// <summary>The height a gauge of size <paramref name="g"/> needs with its maximum label under its end.</summary>
    public static double HeightWithMax(double g, Layout.GaugeShape shape) => Math.Max(g, Math.Ceiling(MaxLabelTop(g, shape) + MaxLabelLine));

    /// <summary>The largest gauge size whose height with the maximum label is at most <paramref name="height"/> (and at most <paramref name="g"/>).</summary>
    public static double FitWithMax(double g, double height, Layout.GaugeShape shape)
    {
        while (g > 20 && HeightWithMax(g, shape) > height) g -= 1;
        return g;
    }

    /// <summary>The right edge of the ring's end cap, for a ring of size <paramref name="g"/>: the maximum label ends there.</summary>
    public static double EndX(double g)
    {
        double k = g / 100, stroke = Math.Round(8 * k), radius = (g - 20 * k) / 2 - stroke / 2;
        return g / 2 + radius * Math.Sin(Math.PI / 4) + stroke / 2;
    }

    /// <summary>The label ends at <paramref name="rightEdge"/>; wider than that, it reaches left of the gauge (its card leaves room).</summary>
    void DrawMaxLabel(DrawingContext dc, double g, double rightEdge)
    {
        if (string.IsNullOrEmpty(MaxLabel)) return;
        var text = Text.Make(this, MaxLabel, Text.Num, MaxLabelSize, false, new SolidColorBrush(Palette.Muted), FontStretches.SemiCondensed);
        double width = text.WidthIncludingTrailingWhitespace;
        double x = Math.Min(rightEdge, ActualWidth) - width;
        dc.DrawText(text, new Point(Math.Round(x), Math.Round(MaxLabelTop(g, Shape))));
    }

    public static readonly DependencyProperty DivisorProperty = Register(nameof(Divisor), typeof(double), 1.0);

    /// <summary>The number shown is Value / Divisor (1024: MB shown as GB); the fill still uses Value / Maximum.</summary>
    public double Divisor { get => (double)GetValue(DivisorProperty); set => SetValue(DivisorProperty, value); }

    /// <summary>The value text at <see cref="ValueFontSize"/>, smaller (down to 16 px) until it is at most <paramref name="maxWidth"/> wide.</summary>
    FormattedText ValueText(double maxWidth, out double size)
    {
        double? shown = Value is { } v && Divisor > 0 ? v / Divisor : Value;
        size = ValueFontSize;
        var brush = new SolidColorBrush(Palette.Text);
        var text = Text.Make(this, Format.Number(shown), Text.Num, size, true, brush, FontStretches.SemiCondensed);
        while (text.Width > maxWidth && size > 16)
        {
            size = Math.Max(16, size - 2);
            text = Text.Make(this, Format.Number(shown), Text.Num, size, true, brush, FontStretches.SemiCondensed);
        }
        return text;
    }

    public static readonly DependencyProperty ShapeProperty = Register(nameof(Shape), typeof(Layout.GaugeShape), Layout.GaugeShape.Ring);

    /// <summary>Ring (the arc) or Bar (the value over a horizontal bar, in the same square); set from the card being built (<see cref="GaugeStyles"/>).</summary>
    public Layout.GaugeShape Shape { get => (Layout.GaugeShape)GetValue(ShapeProperty); set => SetValue(ShapeProperty, value); }

    public RingGauge()
    {
        Width = Height = 64;
        SnapsToDevicePixels = true;
        Shape = GaugeStyles.Take();
    }

    double Fraction(double? v) => v is { } x && double.IsFinite(x) && Maximum > 0 ? Math.Clamp(x / Maximum, 0, 1) : 0;

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));   // the whole square takes the right-click
        if (Shape == Layout.GaugeShape.Bar) { RenderBar(dc); return; }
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
            var colour = Warn ? Thresholds.GaugeFill(frac, Accent) : Accent;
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

        DrawMaxLabel(dc, g, EndX(g));   // under the arc's end (bottom right)
        if (!ShowText) return;
        // the value and the label stay inside the ring's opening (a long number gets smaller, a renamed label is cut with "…")
        double opening = Math.Max(20, Math.Min(ActualWidth, ActualHeight > 0 ? ActualHeight : ActualWidth) * 0.62);
        var value = ValueText(opening, out double valueSize);
        // a long label ("/ 64 GB") gets smaller down to 18 pt, then is cut with "…"
        double unitPt = UnitPt;
        var unit = Text.Make(this, UnitLabel, Text.Num, Text.Pt(unitPt), false, new SolidColorBrush(Palette.Muted), FontStretches.SemiCondensed);
        while (unit.WidthIncludingTrailingWhitespace > opening && unitPt > 18)
        {
            unitPt = Math.Max(18, unitPt - 1);
            unit = Text.Make(this, UnitLabel, Text.Num, Text.Pt(unitPt), false, new SolidColorBrush(Palette.Muted), FontStretches.SemiCondensed);
        }
        if (unit.WidthIncludingTrailingWhitespace > opening)
        {
            unit.MaxTextWidth = opening;
            unit.MaxLineCount = 1;
            unit.Trimming = TextTrimming.CharacterEllipsis;
        }
        // Value and unit form one block centred on the ring: from the value's cap top to the unit's baseline, with a
        // 4 px gap between the value's baseline and the unit's cap top (caps ≈ 0.72 em in Bahnschrift).
        const double Cap = 0.72, Gap = 4;
        double valueCap = Cap * valueSize, unitCap = Cap * Text.Pt(unitPt);
        double blockTop = c.Y - (valueCap + Gap + unitCap) / 2;
        double valueTop = Math.Round(blockTop - (value.Baseline - valueCap));
        double unitTop = Math.Round(blockTop + valueCap + Gap - (unit.Baseline - unitCap));
        dc.DrawText(value, new Point(Math.Round(c.X - value.Width / 2), valueTop));
        dc.DrawText(unit, new Point(Math.Round(c.X - unit.WidthIncludingTrailingWhitespace / 2), unitTop));
    }

    /// <summary>
    /// The bar shape, in the same square as the ring: the value and its label centred in the upper part, then a thick
    /// pill-shaped bar across the square (same fill colours, glow and peak line as the ring).
    /// </summary>
    void RenderBar(DrawingContext dc)
    {
        double g = Math.Min(ActualWidth, ActualHeight);
        if (g <= 0) return;
        double k = g / 100;
        double inset = 8 * k, barH = Math.Max(8, Math.Round(14 * k)), r = barH / 2;
        var bar = new Rect(inset, Math.Round(g * 0.70), Math.Max(1, g - 2 * inset), barH);

        var track = new RectangleGeometry(bar, r, r);
        dc.DrawGeometry(new SolidColorBrush(Palette.Dim), null, track);
        double frac = Fraction(Value);
        if (frac > 0)
        {
            var colour = Warn ? Thresholds.GaugeFill(frac, Accent) : Accent;
            var fill = new Rect(bar.X, bar.Y, Math.Max(bar.Width * frac, barH), barH);
            // soft glow around the fill, then the fill clipped to the track
            foreach (var (grow, alpha) in new[] { (barH * 0.5, (byte)28), (barH * 0.22, (byte)56) })
            {
                var glow = fill;
                glow.Inflate(grow, grow);
                dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(alpha, colour.R, colour.G, colour.B)), null, glow, r + grow, r + grow);
            }
            dc.PushClip(track);
            dc.DrawRoundedRectangle(new SolidColorBrush(colour), null, fill, r, r);
            dc.Pop();
        }
        double peak = Fraction(Peak);
        if (peak > 0)
        {
            double px = Math.Round(bar.X + (bar.Width - 3) * peak);
            dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), null, new Rect(px - 1, bar.Y - 3, 5, barH + 6));
            dc.DrawRectangle(Brushes.White, null, new Rect(px, bar.Y - 3, 3, barH + 6));
        }

        DrawMaxLabel(dc, g, bar.Right);   // under the bar's right end
        if (!ShowText) return;
        var value = ValueText(bar.Width, out double valueSize);
        var unit = Text.Make(this, UnitLabel, Text.Num, Text.Pt(UnitPt), false, new SolidColorBrush(Palette.Muted), FontStretches.SemiCondensed);
        if (unit.WidthIncludingTrailingWhitespace > bar.Width)
        {
            unit.MaxTextWidth = bar.Width;
            unit.MaxLineCount = 1;
            unit.Trimming = TextTrimming.CharacterEllipsis;
        }
        // value and label as one block centred between the top and the bar (caps ≈ 0.72 em in Bahnschrift)
        const double Cap = 0.72, Gap = 4;
        double valueCap = Cap * valueSize, unitCap = Cap * Text.Pt(UnitPt);
        double blockTop = (bar.Y - 6 - (valueCap + Gap + unitCap)) / 2;
        double valueTop = Math.Round(blockTop - (value.Baseline - valueCap));
        double unitTop = Math.Round(blockTop + valueCap + Gap - (unit.Baseline - unitCap));
        double cx = g / 2;
        dc.DrawText(value, new Point(Math.Round(cx - value.Width / 2), valueTop));
        dc.DrawText(unit, new Point(Math.Round(cx - unit.WidthIncludingTrailingWhitespace / 2), unitTop));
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
