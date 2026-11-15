using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using PcStatDisplay.Layout;
using PcStatDisplay.Models;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// A reading on one line, for horizontal separators: muted name (24 px), bold value (36 px, down to 28 px to fit)
/// and muted unit. If it still doesn't fit, the unit is dropped, then the name is shortened to its last word, then left
/// out. The clock and date show only their value. Numbers keep their decimals only below 100.
/// </summary>
public class BarItem : Canvas
{
    public const double ValueSize = 36, MinValueSize = 28, LabelSize = 24;

    public static readonly DependencyProperty DefProperty = Register(nameof(Def), typeof(SensorDef), null);
    public static readonly DependencyProperty SnapshotProperty = Register(nameof(Snapshot), typeof(PanelSnapshot), null);
    public static readonly DependencyProperty TextValueProperty = Register(nameof(TextValue), typeof(string), null);

    static DependencyProperty Register(string name, Type type, object? def) =>
        DependencyProperty.Register(name, type, typeof(BarItem), new PropertyMetadata(def, (d, _) => ((BarItem)d).Refresh()));

    public SensorDef? Def { get => (SensorDef?)GetValue(DefProperty); set => SetValue(DefProperty, value); }
    public PanelSnapshot? Snapshot { get => (PanelSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    public string? TextValue { get => (string?)GetValue(TextValueProperty); set => SetValue(TextValueProperty, value); }

    const double Inset = 6;
    static readonly FontFamily Font = Text.Num;
    readonly TextBlock _line = new() { FontFamily = Font, FontStretch = FontStretches.SemiCondensed, FontSize = ValueSize };
    readonly Run _name = new() { FontSize = LabelSize, Foreground = new SolidColorBrush(Palette.Muted) };
    readonly Run _value = new() { FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Palette.Text) };
    readonly Run _unit = new() { FontSize = LabelSize, Foreground = new SolidColorBrush(Palette.Muted) };
    double _arranged = double.NaN;

    public BarItem()
    {
        Background = Brushes.Transparent;   // the whole item takes the right-click
        _line.Inlines.Add(_name);
        _line.Inlines.Add(_value);
        _line.Inlines.Add(_unit);
        Children.Add(_line);
        SetLeft(_line, Inset);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (arrangeSize.Width != _arranged)
        {
            _arranged = arrangeSize.Width;
            Refresh();
            _line.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }
        return base.ArrangeOverride(arrangeSize);
    }

    static double Measure(string text, double size, bool bold) =>
        new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(Font, FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.SemiCondensed),
            size, Brushes.White, null, TextFormattingMode.Display, 1.0).WidthIncludingTrailingWhitespace;

    void Refresh()
    {
        var def = Def;
        double w = !double.IsNaN(_arranged) && _arranged > 0 ? _arranged : Width;
        if (def is null || double.IsNaN(w) || w <= 0) return;
        double inner = w - 2 * Inset;

        var (reading, shownUnit) = def.IsText ? (null, "") : Units.Shown(def.Value!(Snapshot ?? PanelSnapshot.Empty), def.Unit);
        string value = def.IsText ? (TextValue ?? Format.Missing)
            : Format.Number(reading, reading is { } r && Math.Abs(r) >= 100 ? 0 : def.Decimals);
        string unit = shownUnit;
        bool valueOnly = def.Id is "sys.clock" or "sys.date";
        // Fallbacks, in order: full name and unit; full name without the unit; last word of the name and unit; value
        // and unit only. Each first tries the value at 36 px down to 28 px.
        (string Name, string Unit)[] forms = valueOnly ? [("", unit)]
            : [(def.Name + " ", unit), (def.Name + " ", ""), (def.Name.Split(' ')[^1] + " ", unit), ("", unit)];

        double size = ValueSize;
        var form = forms[0];
        double LineWidth((string Name, string Unit) f, double s) =>
            Measure(f.Name, LabelSize, false) + Measure(value, s, true) + Measure(f.Unit, LabelSize, false);
        foreach (var f in forms)
        {
            form = f;
            for (size = ValueSize; size > MinValueSize && LineWidth(f, size) > inner; size -= 2) { }
            if (LineWidth(f, size) <= inner) break;
        }
        _name.Text = form.Name;
        _value.Text = value;
        _value.FontSize = size;
        _unit.Text = form.Unit;
        bool fits = LineWidth(form, size) <= inner;
        _line.TextTrimming = fits ? TextTrimming.None : TextTrimming.CharacterEllipsis;   // only long text (a model name)
        _line.Width = fits ? double.NaN : inner;
        _line.Foreground = new SolidColorBrush(def.Accent);
        double h = !double.IsNaN(Height) && Height > 0 ? Height : CanvasGeometry.StripH;
        SetTop(_line, Math.Round((h - size * 1.2) / 2));
    }
}
