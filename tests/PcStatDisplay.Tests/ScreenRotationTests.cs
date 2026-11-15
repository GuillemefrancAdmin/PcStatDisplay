using PcStatDisplay.Hosting;
using static PcStatDisplay.Hosting.ScreenRotation;

namespace PcStatDisplay.Tests;

public class ScreenRotationTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Right_then_left_returns_to_the_start(int start)
    {
        Assert.Equal(start, Next(Next(start, clockwise: true), clockwise: false));
        Assert.Equal(start, Next(Next(start, clockwise: false), clockwise: true));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Four_turns_return_to_the_start(bool clockwise)
    {
        int o = 0;
        var seen = new HashSet<int>();
        for (int i = 0; i < 4; i++) seen.Add(o = Next(o, clockwise));
        Assert.Equal(0, o);
        Assert.Equal(4, seen.Count);   // passes through every orientation
    }

    [Fact]
    public void Clockwise_from_landscape_is_portrait_flipped()
    {
        Assert.Equal(3, Next(0, clockwise: true));    // DMDO_270
        Assert.Equal(1, Next(0, clockwise: false));   // DMDO_90, "Portrait"
    }

    [Fact]
    public void A_turn_swaps_width_and_height() => Assert.Equal((400, 1280), Turned(1280, 400));

    [Theory]
    [InlineData(0, null)]
    [InlineData(-2, "doesn't support this orientation")]
    [InlineData(1, "needs a restart")]
    [InlineData(-3, "couldn't save the setting")]
    [InlineData(-5, "code -5")]
    public void Errors_are_readable(int code, string? expected)
    {
        if (expected is null) Assert.Null(Error(code));
        else Assert.Contains(expected, Error(code));
    }
}
