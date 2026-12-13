using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ColorSumTests
{
    [Fact]
    public void Color_channel_access_accepts_native_indices_and_returns_none_outside_rgba()
    {
        var color = new Color(10,20,30,40);
        IColorType<byte> channels = color;
        Assert.Equal((byte)10,color.Channel((nuint)0));
        Assert.Equal((byte)20,channels.Channel((nuint)1));
        Assert.Equal((byte)30,color.Channel((nuint)2));
        Assert.Equal((byte)40,color.Channel((nuint)3));
        Assert.Null(color.Channel((nuint)4));
        Assert.Null(channels.Channel(nuint.MaxValue));
    }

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
#if DEBUG
        Assert.Throws<OverflowException>(() => new ColorSum().Subtract(new Color(1, 0, 0)));
#else
        var wrapped = new ColorSum();
        wrapped.Subtract(new Color(1, 0, 0));
        Assert.Equal(new ColorSum { R = uint.MaxValue, A = uint.MaxValue - 254, Counter = uint.MaxValue }, wrapped);
#endif
        var sum = new ColorSum();
        sum.Add(new(1, 2, 3));
        sum.Clear();
        Assert.Equal(default, sum);
    }

    [Fact]
    public void ColorSumAverageUsesUnsignedIntegerDivisionBeforeByteTruncation()
    {
        var thirds = new ColorSum { R = 1024, G = 1, B = uint.MaxValue, A = 255, Counter = 3 };
        Assert.Equal(new Color(85, 0, 85, 85), thirds.Average());
        var wideDivisor = new ColorSum { R = uint.MaxValue, G = 65535, B = 256, Counter = 256 };
        Assert.Equal(new Color(255, 255, 1, 0), wideDivisor.Average());
    }

    [Fact]
    public void ColorIntegerHelpersUseRgbOnlyAndBuildProfileOverflow()
    {
        var color = ColorI32.New(new Color(10, 20, 30, 0));
        Assert.Equal(new ColorI32(5, 8, 13), color.Diff(new(5, 12, 17)));
        Assert.Equal(258, color.DistanceSquared(new(5, 12, 17)));
        Assert.Equal(20, color.Grayscale);
        Assert.Equal(30, color.Absolute);
        Assert.Equal("#0A141E", new Color(10, 20, 30).ToHexString());
#if DEBUG
        Assert.Throws<OverflowException>(() => new ColorI32(int.MaxValue, 0, 0).Add(new(1, 0, 0)));
#else
        Assert.Equal(new ColorI32(int.MinValue, 0, 0), new ColorI32(int.MaxValue, 0, 0).Add(new(1, 0, 0)));
#endif
    }

    [Fact]
    public void Color_accumulator_and_integer_color_overflow_follow_Rust_build_profile()
    {
#if DEBUG
        Assert.Throws<OverflowException>(() => new ColorI32(int.MaxValue, 0, 0).Add(new(1, 0, 0)));
        Assert.Throws<OverflowException>(() => new ColorI32(0, 0, 0).Diff(new(int.MinValue, 0, 0)));
        Assert.Throws<OverflowException>(() => new ColorI32(int.MaxValue, 0, 0).DistanceSquared(new(0, 0, 0)));
        Assert.Throws<OverflowException>(() => new ColorI32(int.MinValue, 0, 0).Absolute);
        Assert.Throws<OverflowException>(() => new ColorSum { R = uint.MaxValue }.Add(new Color(1, 0, 0)));
        Assert.Throws<OverflowException>(() => { var value = new ColorSum { R = uint.MaxValue }; value.Merge(new ColorSum { R = 1 }); });
        Assert.Throws<OverflowException>(() => { var value = new ColorSum(); value.Unmerge(new ColorSum { R = 1 }); });
#else
        var sum = new ColorSum { R = uint.MaxValue, A = uint.MaxValue, Counter = uint.MaxValue };
        sum.Add(new Color(2, 3, 4, 5));
        var underflow = new ColorSum();
        underflow.Subtract(new Color(1, 0, 0));
        var merge = new ColorSum { R = uint.MaxValue, Counter = uint.MaxValue };
        merge.Merge(new ColorSum { R = 1, Counter = 1 });
        var unmerge = new ColorSum();
        unmerge.Unmerge(new ColorSum { R = 1, Counter = 1 });
        var thirdsAverage = new ColorSum { R = 1024, G = 1, B = uint.MaxValue, A = 255, Counter = 3 }.Average();
        var wideDivisorAverage = new ColorSum { R = uint.MaxValue, G = 65535, B = 256, Counter = 256 }.Average();
        var max = new ColorI32(int.MaxValue, 0, 0);
        var min = new ColorI32(int.MinValue, 0, 0);
        var output = new[]
        {
            $"sum-add={sum.R},{sum.G},{sum.B},{sum.A},{sum.Counter}",
            $"sum-sub={underflow.R},{underflow.G},{underflow.B},{underflow.A},{underflow.Counter}",
            $"sum-merge={merge.R},{merge.G},{merge.B},{merge.A},{merge.Counter}",
            $"sum-unmerge={unmerge.R},{unmerge.G},{unmerge.B},{unmerge.A},{unmerge.Counter}",
            $"sum-average-thirds={thirdsAverage.R},{thirdsAverage.G},{thirdsAverage.B},{thirdsAverage.A}",
            $"sum-average-wide-divisor={wideDivisorAverage.R},{wideDivisorAverage.G},{wideDivisorAverage.B},{wideDivisorAverage.A}",
            $"i32-add={max.Add(new(1, 0, 0)).R},0,0",
            $"i32-diff={new ColorI32(0, 0, 0).Diff(min).R},0,0",
            $"i32-distance-squared={max.DistanceSquared(new(0, 0, 0))}",
            $"i32-absolute-min={min.Absolute}"
        };
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Color", "overflow-release.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, string.Join("\n", output) + "\n");
#endif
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
        Assert.Equal(expected[^1], Color.PaletteColor(nuint.MaxValue));
    }

    [Fact]
    public void ColorSumCheckedAdditionAndUnmergeFailuresMatchDebugRustOverflow()
    {
        var sum = new ColorSum { R = uint.MaxValue };
#if DEBUG
        Assert.Throws<OverflowException>(() => sum.Add(new Color(1, 0, 0)));

        sum = new ColorSum { Counter = 1 };
        Assert.Throws<OverflowException>(() => sum.Unmerge(new ColorSum { Counter = 2 }));
#else
        sum.Add(new Color(1, 0, 0));
        Assert.Equal(0u, sum.R);

        sum = new ColorSum { Counter = 1 };
        sum.Unmerge(new ColorSum { Counter = 2 });
        Assert.Equal(uint.MaxValue, sum.Counter);
#endif
    }
}
