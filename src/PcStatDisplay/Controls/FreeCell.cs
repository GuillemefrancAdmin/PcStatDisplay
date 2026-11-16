using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// A free grid cell or empty placeholder while the panel is unlocked: a dashed rounded outline with "Click to add",
/// or just a "+" when it is too small for the text (a single ≈ 64 px grid cell).
/// </summary>
public class FreeCell : Canvas
{
    readonly Rectangle _outline = new()
    {
        RadiusX = 8, RadiusY = 8, Stroke = new SolidColorBrush(Palette.Divider), StrokeThickness = 1.5,
        StrokeDashArray = [4, 3], Fill = new SolidColorBrush(Color.FromArgb(18, 255, 255, 255)),
    };
    readonly TextBlock _text = new()
    {
        Text = "Click to add", FontFamily = Text.Num, FontStretch = FontStretches.SemiCondensed,
        FontSize = 24, Foreground = new SolidColorBrush(Palette.Muted), TextWrapping = TextWrapping.Wrap,
        TextAlignment = TextAlignment.Center,
    };

    public FreeCell()
    {
        Height = StatTile.TileHeight;
        Background = Brushes.Transparent;   // the whole placeholder takes the right-click
        if (!Display.ShowOutlines) _outline.Stroke = null;   // edit outlines hidden: only the faint fill and "+"
        Children.Add(_outline);
        Children.Add(_text);
        SizeChanged += (_, _) => Layout();
    }

    void Layout()
    {
        double w = ActualWidth, h = ActualHeight;
        SetLeft(_outline, 4);
        SetTop(_outline, 4);
        _outline.Width = Math.Max(0, w - 8);
        _outline.Height = Math.Max(0, h - 8);
        bool compact = w < 120;
        _text.Text = compact ? "+" : "Click to add";
        _text.FontSize = compact ? 28 : 24;
        _text.Width = Math.Max(0, w - 16);
        SetLeft(_text, 8);
        SetTop(_text, compact ? Math.Max(4, (h - 34) / 2) : Math.Max(6, (h - 58) / 2));
    }
}
