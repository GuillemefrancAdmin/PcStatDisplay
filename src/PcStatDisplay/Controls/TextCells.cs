using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>Muted label with the bold value + unit under it (both left-aligned).</summary>
public class StatCell : Canvas
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(StatCell), new PropertyMetadata("", (d, e) => ((StatCell)d)._label.Text = (string)e.NewValue));
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(string), typeof(StatCell), new PropertyMetadata("", (d, e) => ((StatCell)d)._value.Text = (string)e.NewValue));
    public static readonly DependencyProperty ValuePtProperty =
        DependencyProperty.Register(nameof(ValuePt), typeof(double), typeof(StatCell), new PropertyMetadata(16.0, (d, e) => ((StatCell)d)._value.FontSize = Text.Pt((double)e.NewValue)));
    public static readonly DependencyProperty LabelPtProperty =
        DependencyProperty.Register(nameof(LabelPt), typeof(double), typeof(StatCell), new PropertyMetadata(10.0, (d, e) =>
        {
            var self = (StatCell)d;
            self._label.FontSize = Text.Pt((double)e.NewValue);
            self.PlaceValue();
        }));

    readonly TextBlock _label = new() { FontSize = Text.Pt(10), Foreground = new SolidColorBrush(Palette.Muted) };
    readonly TextBlock _value = new() { FontSize = Text.Pt(16), FontWeight = FontWeights.Bold };

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double ValuePt { get => (double)GetValue(ValuePtProperty); set => SetValue(ValuePtProperty, value); }
    public double LabelPt { get => (double)GetValue(LabelPtProperty); set => SetValue(LabelPtProperty, value); }

    public StatCell()
    {
        Children.Add(_label);
        Children.Add(_value);
        PlaceValue();
    }

    /// <summary>The value starts just under the label's glyphs (a Segoe UI cell is ~1.33 × its font size).</summary>
    void PlaceValue() => SetTop(_value, Math.Round(_label.FontSize * 1.2));
}

/// <summary>
/// Bold value right-aligned in (Width − UnitWidth) and the muted unit in the last UnitWidth px, so the value's
/// right edge is fixed and the unit follows it. Place at the item's x; Width = right − x.
/// </summary>
public class ValueUnit : Grid
{
    public static readonly DependencyProperty UnitWidthProperty =
        DependencyProperty.Register(nameof(UnitWidth), typeof(double), typeof(ValueUnit), new PropertyMetadata(46.0, (d, e) =>
            ((ValueUnit)d).ColumnDefinitions[1].Width = new GridLength((double)e.NewValue)));

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(string), typeof(ValueUnit), new PropertyMetadata("", (d, e) => ((ValueUnit)d)._value.Text = (string)e.NewValue));
    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.Register(nameof(Unit), typeof(string), typeof(ValueUnit), new PropertyMetadata("", (d, e) => ((ValueUnit)d)._unit.Text = (string)e.NewValue));
    public static readonly DependencyProperty PtProperty =
        DependencyProperty.Register(nameof(Pt), typeof(double), typeof(ValueUnit), new PropertyMetadata(12.0, (d, e) =>
        {
            var self = (ValueUnit)d;
            self._value.FontSize = self._unit.FontSize = Text.Pt((double)e.NewValue);
        }));
    public static readonly DependencyProperty ValueBrushProperty =
        DependencyProperty.Register(nameof(ValueBrush), typeof(Brush), typeof(ValueUnit), new PropertyMetadata(null, (d, e) => ((ValueUnit)d)._value.Foreground = (Brush?)e.NewValue ?? new SolidColorBrush(Palette.Text)));

    readonly TextBlock _value = new() { FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Right, FontSize = Text.Pt(12) };
    readonly TextBlock _unit = new() { Foreground = new SolidColorBrush(Palette.Muted), FontSize = Text.Pt(12) };

    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public string Unit { get => (string)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }
    public double Pt { get => (double)GetValue(PtProperty); set => SetValue(PtProperty, value); }
    public double UnitWidth { get => (double)GetValue(UnitWidthProperty); set => SetValue(UnitWidthProperty, value); }
    public Brush? ValueBrush { get => (Brush?)GetValue(ValueBrushProperty); set => SetValue(ValueBrushProperty, value); }

    public ValueUnit()
    {
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
        _value.HorizontalAlignment = HorizontalAlignment.Right;
        // Long values may spill left of the box rather than being clipped.
        ClipToBounds = false;
        Children.Add(_value);
        Children.Add(_unit);
        SetColumn(_unit, 1);
    }
}

/// <summary>Muted label, then the bold value + unit 5 px after it, sharing a baseline.</summary>
public class InlineStat : StackPanel
{
    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(InlineStat), new PropertyMetadata("", (d, e) => ((InlineStat)d)._label.Text = (string)e.NewValue));
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(string), typeof(InlineStat), new PropertyMetadata("", (d, e) => ((InlineStat)d)._value.Text = (string)e.NewValue));
    public static readonly DependencyProperty PtProperty =
        DependencyProperty.Register(nameof(Pt), typeof(double), typeof(InlineStat), new PropertyMetadata(12.0, (d, e) => ((InlineStat)d)._value.FontSize = Text.Pt((double)e.NewValue)));
    public static readonly DependencyProperty LabelPtProperty =
        DependencyProperty.Register(nameof(LabelPt), typeof(double), typeof(InlineStat), new PropertyMetadata(10.0, (d, e) => ((InlineStat)d)._label.FontSize = Text.Pt((double)e.NewValue)));

    readonly TextBlock _label = new() { Foreground = new SolidColorBrush(Palette.Muted), FontSize = Text.Pt(10), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 1) };
    readonly TextBlock _value = new() { FontWeight = FontWeights.Bold, FontSize = Text.Pt(12), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(5, 0, 0, 0) };

    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string Value { get => (string)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Pt { get => (double)GetValue(PtProperty); set => SetValue(PtProperty, value); }
    public double LabelPt { get => (double)GetValue(LabelPtProperty); set => SetValue(LabelPtProperty, value); }

    public InlineStat()
    {
        Orientation = Orientation.Horizontal;
        Children.Add(_label);
        Children.Add(_value);
    }
}
