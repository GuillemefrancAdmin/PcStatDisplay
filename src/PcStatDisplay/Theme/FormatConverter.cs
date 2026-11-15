using System.Globalization;
using System.Windows.Data;

namespace PcStatDisplay.Theme;

/// <summary>XAML access to <see cref="Format.ByKind"/>: ConverterParameter is the format kind (temp, w, mb, kbs...).</summary>
public sealed class FormatConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Format.ByKind(value is double d ? d : null, parameter as string);

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
