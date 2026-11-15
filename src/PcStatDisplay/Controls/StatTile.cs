using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using PcStatDisplay.Layout;
using PcStatDisplay.Models;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// Secondary card, 92 px tall: the card's name (24 px, accent colour), its value (40 px, with a muted 24 px unit) and,
/// when the reading has one, a bar at the bottom. Fed by <see cref="Def"/> and either <see cref="Snapshot"/> (numbers)
/// or <see cref="TextValue"/> (text cards). If the value doesn't fit the width, the unit moves to the name line, then
/// the value shrinks in 2 px steps down to 28 px; text that still doesn't fit wraps to two 24 px lines ending in "…".
/// Numbers keep their decimals only below 100.
/// </summary>
public class StatTile : Canvas
{
    public const double TileHeight = 92, ValueSize = 40, MinValueSize = 28, LabelSize = 24;
    /// <summary>A compact tile (for a 2×1 card or block, ≈ 64 px tall): name and a 32 px value, no bar.</summary>
    public const double CompactHeight = 63, CompactValueSize = 32;
    const double ValueTop = 28, BarTop = 78, CompactValueTop = 26;

    public static readonly DependencyProperty DefProperty = Register(nameof(Def), typeof(SensorDef), null);
    public static readonly DependencyProperty SnapshotProperty = Register(nameof(Snapshot), typeof(PanelSnapshot), null);
    public static readonly DependencyProperty TextValueProperty = Register(nameof(TextValue), typeof(string), null);
    public static readonly DependencyProperty InsetProperty = Register(nameof(Inset), typeof(double), 6.0);
    public static readonly DependencyProperty CompactProperty = Register(nameof(Compact), typeof(bool), false);

    static DependencyProperty Register(string name, Type type, object? def) =>
        DependencyProperty.Register(name, type, typeof(StatTile), new PropertyMetadata(def, (d, _) => ((StatTile)d).Refresh()));

    public SensorDef? Def { get => (SensorDef?)GetValue(DefProperty); set => SetValue(DefProperty, value); }
    public PanelSnapshot? Snapshot { get => (PanelSnapshot?)GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    public string? TextValue { get => (string?)GetValue(TextValueProperty); set => SetValue(TextValueProperty, value); }
    public double Inset { get => (double)GetValue(InsetProperty); set => SetValue(InsetProperty, value); }
    /// <summary>Two lines only (name, then a value of 32 px down to 28 px), no bar, <see cref="CompactHeight"/> tall.</summary>
    public bool Compact { get => (bool)GetValue(CompactProperty); set => SetValue(CompactProperty, value); }

    static readonly FontFamily Font = Controls.Text.Num;

    readonly TextBlock _name = Block(LabelSize, bold: true);
    readonly TextBlock _nameUnit = Block(LabelSize, bold: false);   // the unit, when it moves up to the name line
    readonly TextBlock _value = Block(ValueSize, bold: true);
    readonly Run _number = new();
    readonly Run _unit = new() { FontSize = LabelSize, FontWeight = FontWeights.Normal, Foreground = new SolidColorBrush(Palette.Muted) };
    readonly MeterBar _bar = new();

    static TextBlock Block(double size, bool bold) => new()
    {
        FontFamily = Font, FontStretch = FontStretches.SemiCondensed, FontSize = size,
        FontWeight = bold ? FontWeights.Bold : FontWeights.Normal, Foreground = new SolidColorBrush(Palette.Text),
    };

    public StatTile()
    {
        Height = TileHeight;
        _nameUnit.Foreground = new SolidColorBrush(Palette.Muted);
        _nameUnit.TextAlignment = TextAlignment.Right;
        _value.Inlines.Add(_number);
        _value.Inlines.Add(_unit);
        Children.Add(_name);
        Children.Add(_nameUnit);
        Children.Add(_value);
        Children.Add(_bar);
        SetTop(_name, 0);
        SetTop(_nameUnit, 0);
        SetTop(_value, ValueTop);
        SetTop(_bar, BarTop);
    }

    double _arranged = double.NaN;

    /// <summary>Lays the parts out for the final width (the fit rule needs it), then arranges them.</summary>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (arrangeSize.Width != _arranged)
        {
            _arranged = arrangeSize.Width;
            Refresh();
            foreach (UIElement child in Children) child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        }
        return base.ArrangeOverride(arrangeSize);
    }

    double Measure(string text, double size, bool bold) =>
        new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(Font, FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.SemiCondensed),
            size, Brushes.White, null, TextFormattingMode.Display, 1.0).WidthIncludingTrailingWhitespace;

    void Refresh()
    {
        var def = Def;
        double w = !double.IsNaN(_arranged) && _arranged > 0 ? _arranged : Width;
        if (def is null || double.IsNaN(w) || w <= 0) return;
        double pad = Inset, inner = w - 2 * pad;

        _name.Text = def.Name;
        _name.Foreground = new SolidColorBrush(def.Accent);
        // a very narrow tile (a head stat of a GPU card): the name ends with "…" rather than leaving the tile
        _name.TextTrimming = TextTrimming.CharacterEllipsis;
        SetLeft(_name, pad);
        SetLeft(_nameUnit, pad);
        _nameUnit.Width = inner;
        SetLeft(_value, pad);

        // Decimals only below 100: "33.1 MB/s", but "9999 MB/s", so big rates still fit.
        var (reading, shownUnit) = def.IsText ? (null, "") : Units.Shown(def.Value!(Snapshot ?? PanelSnapshot.Empty), def.Unit);
        string number = def.IsText ? (TextValue ?? Format.Missing)
            : Format.Number(reading, reading is { } r && Math.Abs(r) >= 100 ? 0 : def.Decimals);
        string unit = shownUnit;
        _number.Text = number;

        // 1. value + unit at 40 px (32 px compact); 2. unit moved to the name line; 3. value smaller, down to 28 px.
        bool compact = Compact;
        Height = compact ? CompactHeight : TileHeight;
        double full = compact ? CompactValueSize : ValueSize;
        double size = full;
        bool unitUp = false;
        if (Measure(number, size, true) + Measure(unit, LabelSize, false) > inner && unit.Length > 0)
            unitUp = Measure(def.Name + "  " + unit.Trim(), LabelSize, true) <= inner;
        double unitWidth = unitUp ? 0 : Measure(unit, LabelSize, false);
        while (size > MinValueSize && Measure(number, size, true) + unitWidth > inner) size -= 2;
        if (!def.IsText && unit.Length > 0 && !unitUp && Measure(number, size, true) + unitWidth > inner)
        {
            // a very narrow tile: the whole number comes first, so the unit goes up anyway and the name gets "…"
            unitUp = true;
            unitWidth = 0;
            size = full;
            while (size > MinValueSize && Measure(number, size, true) > inner) size -= 2;
        }
        _name.MaxWidth = Math.Max(0, inner - (unitUp ? Measure(unit.Trim(), LabelSize, false) + 8 : 0));

        _unit.Text = unitUp ? "" : unit;
        _nameUnit.Text = unitUp ? unit.Trim() : "";
        _nameUnit.Visibility = unitUp ? Visibility.Visible : Visibility.Collapsed;

        bool fits = Measure(number, size, true) + unitWidth <= inner;
        if (def.IsText && !fits && compact)
        {
            // Long text in a compact tile: one 24 px line, then "…".
            _value.FontSize = _number.FontSize = LabelSize;
            _value.FontWeight = FontWeights.Bold;
            _value.TextWrapping = TextWrapping.NoWrap;
            _value.TextTrimming = TextTrimming.CharacterEllipsis;
            _value.Width = inner;
            _value.MaxHeight = double.PositiveInfinity;
            _value.Tag = null;
        }
        else if (def.IsText && !fits)
        {
            // Long text (a model name): two 24 px lines under the name, then "…".
            _value.FontSize = _number.FontSize = LabelSize;
            _value.FontWeight = FontWeights.Bold;
            _value.TextWrapping = TextWrapping.Wrap;
            _value.TextTrimming = TextTrimming.CharacterEllipsis;
            _value.Width = inner;
            _value.MaxHeight = 2 * Math.Ceiling(LabelSize * 1.2);
            _value.Tag = null;
        }
        else
        {
            _value.FontSize = _number.FontSize = size;
            _value.TextWrapping = TextWrapping.NoWrap;
            // still too wide at 28 px (only in a very narrow tile): "…" rather than leaving the tile
            _value.TextTrimming = fits ? TextTrimming.None : TextTrimming.CharacterEllipsis;
            _value.Width = fits ? double.NaN : Math.Max(0, inner);
            _value.MaxHeight = double.PositiveInfinity;
            _value.Tag = size >= ValueSize ? "main" : null;   // full-size values count as main values
        }
        SetTop(_value, compact ? CompactValueTop + (full - _value.FontSize) * 0.5 : ValueTop + (ValueSize - _value.FontSize) * 0.6);

        if (def.Bar is { } bar && !compact)
        {
            _bar.Visibility = Visibility.Visible;
            _bar.Accent = def.Accent;
            _bar.Maximum = bar.Max;
            _bar.Limit1 = bar.L1;
            _bar.Limit2 = bar.L2;
            _bar.Limit3 = bar.L3;
            _bar.Value = reading;
            SetLeft(_bar, pad);
            _bar.Width = Math.Max(0, inner);
        }
        else _bar.Visibility = Visibility.Collapsed;
    }
}
