using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace PcStatDisplay.Controls;

/// <summary>FormattedText helpers for controls that draw or measure their own text (Display metrics).</summary>
static class Text
{
    public static readonly FontFamily Ui = new("Segoe UI");
    public static readonly FontFamily Num = new("Bahnschrift");

    public static FormattedText Make(Visual visual, string text, FontFamily family, double size, bool bold, Brush brush,
        FontStretch? stretch = null) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(family, FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, stretch ?? FontStretches.Normal),
            size, brush, null, TextFormattingMode.Display, VisualTreeHelper.GetDpi(visual).PixelsPerDip);

    /// <summary>Text advance width, like PIL's getlength (trailing spaces included).</summary>
    public static double Width(Visual visual, string text, FontFamily family, double size, bool bold) =>
        Make(visual, text, family, size, bold, Brushes.White).WidthIncludingTrailingWhitespace;

    public static double Pt(double pt) => pt * 4 / 3;

    /// <summary>Width of <paramref name="text"/> in the panel's number font (Bahnschrift SemiCondensed), at 1 px per dip.</summary>
    public static double NumWidth(string text, double size, bool bold) =>
        new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(Num, FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.SemiCondensed),
            size, Brushes.White, null, TextFormattingMode.Display, 1.0).WidthIncludingTrailingWhitespace;
}
