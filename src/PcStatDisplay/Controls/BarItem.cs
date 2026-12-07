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
    /// <summary>A tight item (a temperature's one-line card): 3 px inset, a hair space between name and value, 36 px tall.</summary>
    public const double TightInset = 3, TightHeight = 36, TightValueSize = 30;
    public const string TightGap = " ";

    public static readonly DependencyProperty TightProperty = Register(nameof(Tight), typeof(bool), false);
    /// <summary>Tight layout: <see cref="TightInset"/> and <see cref="TightGap"/>, for the smallest one-line cards.</summary>
    public bool Tight { get => (bool)GetValue(TightProperty); set => SetValue(TightProperty, value); }

    public static readonly DependencyProperty DefProperty = Register(nameof(Def), typeof(SensorDef), null);
    public static readonly DependencyProperty SnapshotProperty = Register(nameof(Snapshot), typeof(PanelSnapshot), null);
    public static readonly DependencyProperty TextValueProperty = Register(nameof(TextValue), typeof(string), null);

    static DependencyProperty Register(string name, Type type, object? def) =>
        DependencyProperty.Register(name, type, typeof(BarItem), new PropertyMetadata(def, (d, _) => ((BarItem)d).Refresh()));

    public SensorDef? Def { get => (SensorDef?)GetValue(DefProperty); set => SetValue(DefProperty, value); }
    public PanelSnapshot? Snapshot { get => (PanelSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    public string? TextValue { get => (string?)GetValue(TextValueProperty); set => SetValue(TextValueProperty, value); }

    double Inset => Tight ? TightInset : 6;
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
        string gap = Tight ? TightGap : " ";
        SetLeft(_line, Inset);

        var (reading, shownUnit) = def.IsText ? (null, "") : Units.Shown(def.Value!(Snapshot ?? PanelSnapshot.Empty), def.Unit);
        string value = def.IsText ? (TextValue ?? Format.Missing)
            : Format.Number(reading, reading is { } r && Math.Abs(r) >= 100 ? 0 : def.Decimals);
        string unit = ReadingMaxes.Unit(def, shownUnit);   // " / 95°C" when the card shows the maximum
        bool valueOnly = def.Id is "sys.clock" or "sys.date";
        // Fallbacks, in order: full name and unit; full name without the unit; last word of the name and unit; value
        // and unit only. Each first tries the value at 36 px down to 28 px.
        // A tight item (a reading's one-line card) keeps the whole name or hides it, then drops the unit, its value going
        // down to 24 px: the value stays whole.
        // With a maximum (" / 95°C"), each form first tries it, then the plain unit: the maximum goes before the name does.
        string name = def.Name + gap, last = def.Name.Split(' ')[^1] + gap;
        // the maximum's forms, widest first, end with the plain unit: " / 95°C", "/95°C", "/95", "°C"
        var units = ReadingMaxes.Forms(def, shownUnit);
        IEnumerable<(string, string)> With(string n) => units.Select(u => (n, u));
        (string Name, string Unit)[] forms = valueOnly ? [("", unit)]
            : Tight ? [.. With(name), .. With(""), ("", "")]
            : [.. With(name), (name, ""), .. With(last), .. With("")];

        double top = Tight ? TightValueSize : ValueSize;   // a tight item is 36 px tall
        double least = Tight ? LabelSize : MinValueSize;
        double size = top;
        var form = forms[0];
        double LineWidth((string Name, string Unit) f, double s) =>
            Measure(f.Name, LabelSize, false) + Measure(value, s, true) + Measure(f.Unit, LabelSize, false);
        foreach (var f in forms)
        {
            form = f;
            for (size = top; size > least && LineWidth(f, size) > inner; size -= 2) { }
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
        _name.Foreground = _line.Foreground;   // the name in the component's colour, as on its tiles and gauges
        // a hidden name: the temperature centred, the name in the tooltip
        bool hidden = Tight && form.Name.Length == 0;
        ToolTip = hidden ? def.Name : null;
        if (hidden && fits) SetLeft(_line, Math.Max(Inset, (w - LineWidth(form, size)) / 2));
        double h = !double.IsNaN(Height) && Height > 0 ? Height : CanvasGeometry.StripH;
        SetTop(_line, Math.Round((h - size * 1.2) / 2));
    }
}
