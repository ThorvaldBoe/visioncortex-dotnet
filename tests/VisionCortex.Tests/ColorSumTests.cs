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
        Assert.Equal(60, color.Absolute);
        Assert.Equal("#0a141e", new Color(10, 20, 30).ToHexString());
        Assert.Throws<OverflowException>(() => new ColorI32(int.MaxValue, 0, 0).Add(new(1, 0, 0)));
    }
}
