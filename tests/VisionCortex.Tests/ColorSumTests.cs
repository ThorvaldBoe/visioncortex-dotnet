using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ColorSumTests
{
    [Fact]
    public void ColorSumAddsMergesAndUsesTruncatingChannelAverageIncludingAlpha()
    {
        var sum = new ColorSum();
        sum.Add(new(1, 4, 9, 0));
        sum.Add(new(4, 5, 8, 255));
        Assert.Equal(new ColorSum { R = 5, G = 9, B = 17, A = 255, Counter = 2 }, sum);
        Assert.Equal(new Color(2, 4, 8, 127), sum.Average());

        var another = new ColorSum();
        another.Add(new(8, 1, 2, 3));
        sum.Merge(another);
        Assert.Equal(new Color(4, 3, 6, 86), sum.Average());
        sum.Unmerge(another);
        sum.Subtract(new(4, 5, 8, 255));
        Assert.Equal(new Color(1, 4, 9, 0), sum.Average());
    }

    [Fact]
    public void EmptyColorSumAverageAndUnsignedUnderflowAreFailures()
    {
        Assert.Throws<DivideByZeroException>(() => new ColorSum().Average());
        Assert.Throws<OverflowException>(() => new ColorSum().Subtract(new Color(1, 0, 0)));
        var sum = new ColorSum();
        sum.Add(new(1, 2, 3));
        sum.Clear();
        Assert.Equal(default, sum);
    }

    [Fact]
    public void ColorIntegerHelpersUseRgbOnlyAndCheckedArithmetic()
    {
        var color = ColorI32.New(new Color(10, 20, 30, 0));
        Assert.Equal(new ColorI32(5, 8, 13), color.Diff(new(5, 12, 17)));
        Assert.Equal(258, color.DistanceSquared(new(5, 12, 17)));
        Assert.Equal(20, color.Grayscale);
        Assert.Equal(30, color.Absolute);
        Assert.Equal("#0A141E", new Color(10, 20, 30).ToHexString());
        Assert.Throws<OverflowException>(() => new ColorI32(int.MaxValue, 0, 0).Add(new(1, 0, 0)));
    }

    [Fact]
    public void ColorConversionsAndPaletteMatchUpstreamConventions()
    {
        var red = new Color(255, 0, 0, 64);
        Assert.Equal(new ColorHsv(0, 1, 1), red.ToHsv());
        Assert.Equal("rgba(255,0,0,0.25098039215686274)", red.ToColorString());
        Assert.Equal(new byte[] { 255, 0, 0 }, red.RgbBytes);
        Assert.Equal((byte)64, red.Channel(3));
        Assert.Null(red.Channel(4));
        Assert.Equal(Color.Red, Color.FromName(ColorName.Red));
        Assert.Equal(Color.PaletteColor(0), Color.PaletteColor(8));
        Assert.Equal(new Color(3, 3, 3, 3), Color.Average4(new(0, 1, 2, 3), new(1, 2, 3, 4), new(2, 3, 4, 5), new(10, 7, 4, 1)));
        Assert.Equal(13, ColorF64.New(new(3, 4, 12)).Magnitude);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ColorI32(256, 0, 0).ToColor());
    }
}
