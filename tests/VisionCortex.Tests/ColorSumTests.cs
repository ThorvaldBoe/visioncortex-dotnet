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
        IColorType<byte> colorChannels = red;
        Assert.Equal((byte)64, colorChannels.Channel(3));
        Assert.Null(colorChannels.Channel(4));
        Assert.Equal(Color.Red, Color.FromName(ColorName.Red));
        Assert.Equal(Color.PaletteColor(0), Color.PaletteColor(8));
        Assert.Equal(new Color(3, 3, 3, 3), Color.Average4(new(0, 1, 2, 3), new(1, 2, 3, 4), new(2, 3, 4, 5), new(10, 7, 4, 1)));
        Assert.Equal(13, ColorF64.New(new(3, 4, 12)).Magnitude);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ColorI32(256, 0, 0).ToColor());
    }

    [Theory]
    [InlineData(255, 0, 0, 0, 1, 1)]
    [InlineData(255, 128, 0, 128.0 / 1530, 1, 1)]
    [InlineData(255, 0, 128, 701.0 / 765, 1, 1)]
    [InlineData(128, 255, 0, 191.0 / 765, 1, 1)]
    [InlineData(0, 255, 128, 319.0 / 765, 1, 1)]
    [InlineData(0, 128, 255, 446.0 / 765, 1, 1)]
    [InlineData(128, 0, 255, 574.0 / 765, 1, 1)]
    [InlineData(0, 0, 0, 0, 0, 0)]
    [InlineData(64, 64, 64, 0, 0, 64.0 / 255)]
    public void HsvConversionCoversEachDominantChannelAndAchromaticCases(
        byte r, byte g, byte b, double hue, double saturation, double value)
    {
        var actual = new Color(r, g, b).ToHsv();
        Assert.Equal(hue, actual.H, 12);
        Assert.Equal(saturation, actual.S, 12);
        Assert.Equal(value, actual.V, 12);
    }

    [Fact]
    public void PaletteMatchesEveryPinnedColorAndWrapsByEight()
    {
        Color[] expected =
        [
            new(216, 51, 74), new(255, 232, 96), new(160, 212, 104), new(72, 207, 173),
            new(79, 193, 233), new(93, 156, 236), new(128, 103, 183), new(172, 146, 236),
        ];

        for (var index = 0; index < expected.Length; index++)
        {
            Assert.Equal(expected[index], Color.PaletteColor(index));
            Assert.Equal(expected[index], Color.PaletteColor(index + 8));
        }
    }

    [Fact]
    public void ColorSumCheckedAdditionAndUnmergeFailuresMatchDebugRustOverflow()
    {
        var sum = new ColorSum { R = uint.MaxValue };
        Assert.Throws<OverflowException>(() => sum.Add(new Color(1, 0, 0)));

        sum = new ColorSum { Counter = 1 };
        Assert.Throws<OverflowException>(() => sum.Unmerge(new ColorSum { Counter = 2 }));
    }
}
