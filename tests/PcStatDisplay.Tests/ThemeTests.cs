using PcStatDisplay.Theme;

namespace PcStatDisplay.Tests;

public class ThresholdTests
{
    static readonly System.Windows.Media.Color Accent = Palette.Mem;

    [Theory]
    [InlineData(79, "accent")]
    [InlineData(80, "warn1")]
    [InlineData(89.9, "warn1")]
    [InlineData(90, "warn2")]
    [InlineData(91, "warn2")]
    [InlineData(95, "hot")]
    [InlineData(100, "hot")]
    public void Bar_steps_at_80_90_95(double value, string expected) =>
        Assert.Equal(Expected(expected), Thresholds.BarFill(value, Accent, 80, 90, 95));

    [Theory]
    [InlineData(89, "accent")]
    [InlineData(90, "warn1")]
    [InlineData(95, "warn2")]
    [InlineData(98, "hot")]
    public void Compute_bar_steps_at_90_95_98(double value, string expected) =>
        Assert.Equal(Expected(expected), Thresholds.BarFill(value, Accent, 90, 95, 98));

    [Fact]
    public void Bar_without_limits_keeps_accent() =>
        Assert.Equal(Accent, Thresholds.BarFill(9999, Accent, null, null, null));

    [Theory]
    [InlineData(0.77, "accent")]
    [InlineData(0.78, "warn1")]
    [InlineData(0.89, "warn1")]
    [InlineData(0.90, "hot")]
    [InlineData(1.0, "hot")]
    public void Gauge_steps_at_78_and_90(double fraction, string expected) =>
        Assert.Equal(Expected(expected), Thresholds.GaugeFill(fraction, Accent));

    static System.Windows.Media.Color Expected(string name) => name switch
    {
        "warn1" => Palette.Warn1,
        "warn2" => Palette.Warn2,
        "hot" => Palette.Hot,
        _ => Accent,
    };
}

public class FormatTests
{
    [Fact]
    public void Missing_values_show_dashes_with_unit()
    {
        Assert.Equal("--", Format.Number(null));
        Assert.Equal("--", Format.Number(double.NaN));
        Assert.Equal("--°C", Format.Temp(null));
        Assert.Equal("-- W", Format.Watts(null));
        Assert.Equal("-- RPM", Format.Rpm(null));
    }

    [Theory]
    [InlineData(47.4, "47°C")]
    [InlineData(47.5, "48°C")]
    public void Temperature_is_whole_degrees(double v, string expected) => Assert.Equal(expected, Format.Temp(v));

    [Fact]
    public void Units_and_decimals()
    {
        Assert.Equal("6.04 W", Format.Watts(6.0412));
        Assert.Equal("61.61 W", Format.Watts(61.6149));
        Assert.Equal("11924 MB", Format.Mb(11923.6));
        Assert.Equal("1014 GB", Format.Gb(1014.2));
        Assert.Equal("4821.3 KB/s", Format.KBs(4821.27));
        Assert.Equal("0.0 KB/s", Format.KBs(0));
        Assert.Equal("33.1 MB/s", Format.MBs(33.08));
        Assert.Equal("1080 RPM", Format.Rpm(1080.4));
        Assert.Equal("46%", Format.Percent(46.2));
    }

    [Theory]
    [InlineData(0, 7, 27, 45, "07:27:45")]
    [InlineData(2, 4, 17, 9, "2d 04:17:09")]
    public void Uptime_format(int d, int h, int m, int s, string expected) =>
        Assert.Equal(expected, Format.Uptime(new TimeSpan(d, h, m, s)));
}
