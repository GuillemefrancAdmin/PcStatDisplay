using System.Windows;
using System.Windows.Media;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// Card title centred across the card with accent bars filling the space either side, and a muted subtitle
/// SubtitleY px below the title's top. The title is measured at runtime so the bars stop exactly TitleGap px from
/// it. Place at the card's top-left; Width = card width.
/// </summary>
public class CardHeader : FrameworkElement
{
    public static readonly DependencyProperty TitleProperty = Register(nameof(Title), typeof(string), "");
    public static readonly DependencyProperty SubtitleProperty = Register(nameof(Subtitle), typeof(string), "");
    public static readonly DependencyProperty AccentProperty = Register(nameof(Accent), typeof(Color), Palette.Cpu);
    public static readonly DependencyProperty TitlePtProperty = Register(nameof(TitlePt), typeof(double), 14.0);
    public static readonly DependencyProperty SubtitlePtProperty = Register(nameof(SubtitlePt), typeof(double), 10.0);
    public static readonly DependencyProperty SubtitleYProperty = Register(nameof(SubtitleY), typeof(double), 24.0);
    /// <summary>Big cards: bars 12 px in from the card edge, 5 px tall at y+12, radius 2, subtitle at y+24.</summary>
    public static readonly DependencyProperty BarInsetProperty = Register(nameof(BarInset), typeof(double), 12.0);
    public static readonly DependencyProperty BarYProperty = Register(nameof(BarY), typeof(double), 12.0);
    public static readonly DependencyProperty BarHeightProperty = Register(nameof(BarHeight), typeof(double), 5.0);
    public static readonly DependencyProperty BarRadiusProperty = Register(nameof(BarRadius), typeof(double), 2.0);
    public static readonly DependencyProperty TitleGapProperty = Register(nameof(TitleGap), typeof(double), 7.0);
    public static readonly DependencyProperty TitleYProperty = Register(nameof(TitleY), typeof(double), 0.0);

    static DependencyProperty Register(string name, Type type, object def) =>
        DependencyProperty.Register(name, type, typeof(CardHeader), new FrameworkPropertyMetadata(def, FrameworkPropertyMetadataOptions.AffectsRender));

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Subtitle { get => (string)GetValue(SubtitleProperty); set => SetValue(SubtitleProperty, value); }
    public Color Accent { get => (Color)GetValue(AccentProperty); set => SetValue(AccentProperty, value); }
    public double TitlePt { get => (double)GetValue(TitlePtProperty); set => SetValue(TitlePtProperty, value); }
    public double SubtitlePt { get => (double)GetValue(SubtitlePtProperty); set => SetValue(SubtitlePtProperty, value); }
    public double SubtitleY { get => (double)GetValue(SubtitleYProperty); set => SetValue(SubtitleYProperty, value); }
    public double BarInset { get => (double)GetValue(BarInsetProperty); set => SetValue(BarInsetProperty, value); }
    public double BarY { get => (double)GetValue(BarYProperty); set => SetValue(BarYProperty, value); }
    public double BarHeight { get => (double)GetValue(BarHeightProperty); set => SetValue(BarHeightProperty, value); }
    public double BarRadius { get => (double)GetValue(BarRadiusProperty); set => SetValue(BarRadiusProperty, value); }
    public double TitleGap { get => (double)GetValue(TitleGapProperty); set => SetValue(TitleGapProperty, value); }
    public double TitleY { get => (double)GetValue(TitleYProperty); set => SetValue(TitleYProperty, value); }

    public CardHeader() => SnapsToDevicePixels = true;

    protected override void OnRender(DrawingContext dc)
    {
        double cw = ActualWidth;
        var accent = new SolidColorBrush(Accent);

        var title = Text.Make(this, Title, Text.Ui, Text.Pt(TitlePt), true, accent);
        double tw = title.WidthIncludingTrailingWhitespace;
        double t0 = Math.Round((cw - tw) / 2), t1 = Math.Round(t0 + tw);
        dc.DrawText(title, new Point(t0, TitleY));

        double left0 = BarInset, left1 = t0 - TitleGap;
        double right0 = t1 + TitleGap, right1 = cw - BarInset;
        if (left1 > left0)
            dc.DrawRoundedRectangle(accent, null, new Rect(left0, BarY, left1 - left0, BarHeight), BarRadius, BarRadius);
        if (right1 > right0)
            dc.DrawRoundedRectangle(accent, null, new Rect(right0, BarY, right1 - right0, BarHeight), BarRadius, BarRadius);

        if (!string.IsNullOrEmpty(Subtitle))
        {
            var sub = Text.Make(this, Subtitle, Text.Ui, Text.Pt(SubtitlePt), false, new SolidColorBrush(Palette.Muted));
            dc.DrawText(sub, new Point(Math.Round((cw - sub.WidthIncludingTrailingWhitespace) / 2), TitleY + SubtitleY));
        }
    }
}

/// <summary>1 px DIVIDER-coloured line.</summary>
public class Divider : FrameworkElement
{
    public Divider()
    {
        Height = 1;
        SnapsToDevicePixels = true;
    }

    protected override void OnRender(DrawingContext dc) =>
        dc.DrawRectangle(new SolidColorBrush(Palette.Divider), null, new Rect(0, 0, ActualWidth, 1));
}
