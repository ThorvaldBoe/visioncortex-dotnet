using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class FoundationalParityTests
{
    private static readonly byte[] WikipediaPixels =
    [
        31, 2, 4, 33, 5, 36,
        12, 26, 9, 10, 29, 25,
        13, 17, 21, 22, 20, 18,
        24, 23, 15, 16, 14, 19,
        30, 8, 28, 27, 11, 7,
        1, 35, 34, 3, 32, 6,
    ];

    private static ColorImage GrayImage(int width, int height, IReadOnlyList<byte> pixels)
    {
        var image = new ColorImage(width, height);
        for (var i = 0; i < pixels.Count; i++) image.SetPixelAt(i, new(pixels[i], pixels[i], pixels[i]));
        return image;
    }

    [Fact]
    public void DefaultColorMatchesDerivedRustDefaultAndConstructorAlpha()
    {
        Assert.Equal(new Color(0, 0, 0, 0), default(Color));
        Assert.Equal((byte)255, new Color(2, 3, 4).A);
        Assert.Equal((byte)17, new Color(2, 3, 4, 17).A);
    }

    [Fact]
    public void FieldUsesRowMajorIndicesAndRejectsWrongVectorLength()
    {
        var field = Field<int>.WithInitial(3, 2, 1);
        Assert.Equal((1, 1), field.Locate(4));
        Assert.Equal(5, field.IndexAt(2, 1));
        Assert.Equal(1, field.Replace(5, 7));
        Assert.Equal(7, field.Get(5));
        Assert.Null(Field<int>.WithVector(2, 2, [1, 2, 3]));
        Assert.NotNull(Field<int>.WithVector(0, 0, []));
    }

    [Fact]
    public void Field_nuint_index_overloads_preserve_large_rust_usize_calculations()
    {
        if (IntPtr.Size != 8) return;

        var field = Field<int>.WithInitial(3, 2, 7);
        var y = (nuint)1_500_000_000;
        var index = unchecked((nuint)4_500_000_000UL);

        Assert.Equal(index, field.IndexAt(0, y));
        Assert.Equal(((nuint)0, y), field.Locate(index));
        Assert.Equal(0, field.Peek(index));
        Assert.False(field.TryPeek(index, out _));
        Assert.Equal(0, field.Replace(index, 9));
        field.Set(index, 9);
        Assert.False(field.TryUpdate(index, static value => value + 1));
        Assert.Equal(7, field.Get(0));
    }

    [Fact]
    public void Field_nuint_index_at_matches_rust_native_overflow_profiles()
    {
        if (IntPtr.Size != 8) return;

        var field = Field<int>.WithInitial(3, 2, 7);
#if DEBUG
        Assert.Throws<OverflowException>(() => field.IndexAt((nuint)0, nuint.MaxValue));
        Assert.Throws<OverflowException>(() => field.IndexAt((nuint)1, nuint.MaxValue / 3));
#else
        Assert.Equal(nuint.MaxValue - 2, field.IndexAt((nuint)0, nuint.MaxValue));
        Assert.Equal((nuint)0, field.IndexAt((nuint)1, nuint.MaxValue / 3));
#endif
    }

    [Fact]
    public void Field_preserves_native_dimensions_when_empty_data_is_valid()
    {
        if (IntPtr.Size != 8) return;

        var width = (nuint)int.MaxValue + 1;
        var field = Field<int>.WithVector(width, 0, [])!;
        Assert.Equal(width, field.WidthUSize);
        Assert.Equal((nuint)0, field.HeightUSize);
        Assert.Equal(width, field.IndexAt((nuint)0, (nuint)1));
        Assert.Equal(((nuint)0, (nuint)1), field.Locate(width));
        Assert.Throws<OverflowException>(() => _ = field.Width);
        Assert.Null(Field<int>.WithVector(width, (nuint)1, []));

        var initialized = Field<int>.WithInitial(width, (nuint)0, 7);
        var defaults = Field<int>.WithDefault<int>(width, (nuint)0);
        Assert.Equal(width, initialized.WidthUSize);
        Assert.Equal(width, defaults.WidthUSize);
        Assert.Empty(initialized.Data);
        Assert.Empty(defaults.Data);

        var maximumWidth = Field<int>.WithVector(nuint.MaxValue, (nuint)0, [])!;
        Assert.Equal(nuint.MaxValue, maximumWidth.WidthUSize);
        Assert.Equal(nuint.MaxValue, maximumWidth.IndexAt((nuint)0, (nuint)1));
#if DEBUG
        Assert.Throws<OverflowException>(() => maximumWidth.IndexAt((nuint)1, (nuint)1));
        Assert.Throws<OverflowException>(() => Field<int>.WithVector(nuint.MaxValue, (nuint)2, []));
#else
        Assert.Equal((nuint)0, maximumWidth.IndexAt((nuint)1, (nuint)1));
        Assert.Null(Field<int>.WithVector(nuint.MaxValue, (nuint)2, []));
#endif
    }

    [Fact]
    public void Field_vector_constructor_checks_large_native_sized_products_without_i32_overflow()
    {
        Assert.Null(Field<int>.WithVector(int.MaxValue, int.MaxValue, []));
    }

    [Fact]
    public void FieldMutableSpanAndIndexedUpdateChangeTheStoredElements()
    {
        var field = Field<int>.WithInitial(3, 2, 1);
        var mutable = field.AsSpan();
        for (var i = 0; i < mutable.Length; i++) mutable[i] = i;
        Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, field.AsReadOnlySpan().ToArray());
        Assert.True(field.TryUpdate(4, static value => value * 2));
        Assert.False(field.TryUpdate(6, static value => value * 2));
        Assert.Equal(8, field.Get(4));
    }

    [Fact]
    public void BinaryImagePreservesRowMajorBitsSafeAccessAndText()
    {
        var image = BinaryImage.FromString("*-*\n-**");
        Assert.Equal(3, image.Width);
        Assert.Equal(2, image.Height);
        Assert.Equal(4UL, image.Area);
        Assert.True(image.GetPixel(2, 1));
        Assert.False(image.GetPixelSafe(-1, 0));
        Assert.False(image.SetPixelSafe(3, 0, true));
        Assert.True(image.SetPixelSafe(0, 0, false));
        Assert.Equal("--*\n-**\n", image.ToString());
        Assert.False(image.GetPixel(3, 0)); // flattened index aliases row 1, column 0 like Rust
        Assert.Throws<IndexOutOfRangeException>(() => image.GetPixel(0, 2));
        Assert.Equal(0UL, new BinaryImage(0, 8).Area);
    }

    [Fact]
    public void ColorImageStoresRgbaAndAppliesPredicateInRowMajorOrder()
    {
        var image = new ColorImage(2, 1);
        image.SetPixel(0, 0, new(20, 30, 40, 50));
        image.SetPixelAt(1, new(200, 150, 100));
        Assert.Equal(new Color(20, 30, 40, 50), image.GetPixel(0, 0));
        Assert.Equal(new Color(200, 150, 100, 255), image.GetPixelAt(1));
        Assert.Null(image.GetPixelSafe(-1, 0));
        Assert.Equal(new[] { false, true }, image.ToBinaryImage(c => c.R >= 100).Pixels);
    }

    [Fact]
    public void Color_and_binary_image_conversion_matches_full_pinned_rgba_and_predicate_order()
    {
        var colors = new[]
        {
            new Color(1, 2, 3, 4), new Color(10, 20, 30, 40), new Color(11, 0, 0, 255),
            new Color(12, 1, 2, 0), new Color(200, 150, 100, 7), new Color(0, 0, 0, 255)
        };
        var colorImage = new ColorImage(3, 2);
        for (var i = 0; i < colors.Length; i++) colorImage.SetPixelAt(i, colors[i]);

        var visited = new List<Color>();
        var binary = colorImage.ToBinaryImage(color =>
        {
            visited.Add(color);
            return color.R > 10 && color.A < 200;
        });
        Assert.Equal(colors, visited);
        Assert.Equal("---\n**-\n", binary.ToString());
        Assert.Equal(new[] { false, false, false, true, true, false }, binary.Pixels);

        var roundTrip = BinaryImage.FromString("*-*\n-**\n").ToColorImage();
        Assert.Equal(new byte[]
        {
            0,0,0,255, 255,255,255,255, 0,0,0,255,
            255,255,255,255, 0,0,0,255, 0,0,0,255
        }, roundTrip.Pixels);
    }

    [Fact]
    public void SummedAreaTableMatchesUpstreamWholeTableAndRegionFixtures()
    {
        var sat = SummedAreaTable.FromColorImage(GrayImage(6, 6, WikipediaPixels));
        Assert.Equal(31u, sat.GetBottomRightSum(0, 0));
        Assert.Equal(71u, sat.GetBottomRightSum(1, 1));
        Assert.Equal(101u, sat.GetBottomRightSum(1, 2));
        Assert.Equal(111u, sat.GetBottomRightSum(5, 0));
        Assert.Equal(111u, sat.GetBottomRightSum(0, 5));
        Assert.Equal(666u, sat.GetBottomRightSum(5, 5));
        Assert.Equal(450u, sat.GetBottomRightSum(4, 4));
        Assert.Equal(186u, sat.GetBottomRightSum(1, 4));
        Assert.Equal(254u, sat.GetBottomRightSum(4, 2));

        Assert.Equal(111u, sat.GetRegionSum(new(2, 3), new(4, 4)));
        Assert.Equal(111u, sat.GetRegionSum(2, 3, 3, 2));
        Assert.Equal(666u, sat.GetRegionSum(0, 0, 6, 6));
        Assert.Equal(111u, sat.GetRegionSum(0, 0, 1, 6));
        Assert.Equal(111u, sat.GetRegionSum(0, 0, 6, 1));
        Assert.Equal(135u, sat.GetRegionSum(2, 4, 3, 2));
        Assert.Equal(249u, sat.GetRegionSum(1, 2, 3, 4));
        Assert.Equal(111.0 / 6.0, sat.GetRegionMean(2, 3, 3, 2), 10);
        Assert.Equal(0u, sat.GetBottomRightSum(-1, 4));
    }

    [Fact]
    public void SummedAreaTableUsesIntegerMeanRgbAndZeroAlphaIsIgnored()
    {
        var image = new ColorImage(2, 1);
        image.SetPixel(0, 0, new(0, 1, 2, 0));
        image.SetPixel(1, 0, new(255, 255, 255, 0));
        var sat = SummedAreaTable.FromColorImage(image);
        Assert.Equal(1u, sat.GetBottomRightSum(0, 0));
        Assert.Equal(256u, sat.GetBottomRightSum(1, 0));
    }

    [Fact]
    public void EmptyAndInvalidRegionsHaveDefinedFailureBehavior()
    {
        var empty = SummedAreaTable.FromColorImage(new ColorImage(0, 0));
        Assert.Equal(0u, empty.GetBottomRightSum(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => empty.GetRegionSum(0, 0, 0, 1));
        var sat = SummedAreaTable.FromColorImage(GrayImage(6, 6, WikipediaPixels));
        Assert.Throws<ArgumentException>(() => sat.GetRegionSum(new(4, 4), new(3, 5)));
    }

    [Fact]
    public void SummedAreaTableMatchesPinnedFullTableEveryRegionAndFailureResults()
    {
        var image = new ColorImage(4, 3);
        for (var y = 0; y < 3; y++)
        for (var x = 0; x < 4; x++)
        {
            var i = y * 4 + x;
            image.SetPixel(x, y, new Color((byte)(i * 19 % 256), (byte)(i * 37 + 11), (byte)(i * 53 + 7)));
        }
        var sat = SummedAreaTable.FromColorImage(image);
        var lines = new List<string>
        {
            $"table|{sat.Width}|{sat.Height}|{string.Join(',', sat.Sums)}",
        };

        var bottomRight = new List<uint>();
        for (var y = -1; y <= sat.Height; y++)
        for (var x = -1; x <= sat.Width; x++) bottomRight.Add(sat.GetBottomRightSum(x, y));
        lines.Add($"bottom-right-grid|{string.Join(',', bottomRight)}");

        for (var top = 0; top < sat.Height; top++)
        for (var bottom = top; bottom < sat.Height; bottom++)
        for (var left = 0; left < 4; left++)
        for (var right = left; right < 4; right++)
        {
            var x = left; var y = top; var width = right - left + 1; var height = bottom - top + 1;
            var sum = sat.GetRegionSum(x, y, width, height);
            var mean = sat.GetRegionMean(x, y, width, height);
            lines.Add($"region|{x},{y},{width},{height}|{sum}|{BitConverter.DoubleToUInt64Bits(mean):x16}");
        }

        var reversed = RecordFailure(() => sat.GetRegionSum(new(2, 1), new(1, 2)));
        lines.Add($"reversed-region|{reversed}");
        var zeroWidth = RecordFailure(() => sat.GetRegionSum(0, 0, 0, 1));
        lines.Add($"zero-width|{zeroWidth}");
        var empty = SummedAreaTable.FromColorImage(new ColorImage(0, 0));
        lines.Add($"empty|{empty.Width}|{empty.Height}|{empty.Sums.Count}");

        var mediumImage = new ColorImage(257, 263);
        for (var y = 0; y < 263; y++)
        for (var x = 0; x < 257; x++)
        {
            var value = (byte)((x * 17 + y * 29 + x * y * 3) % 256);
            mediumImage.SetPixel(x, y, new Color(value, value, value));
        }
        var medium = SummedAreaTable.FromColorImage(mediumImage);
        lines.Add($"medium-table|{medium.Width}|{medium.Height}|{string.Join(',', medium.Sums)}");

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Sat", "full-output.snap"));
        Assert.Equal(fixture, actual);

        static string RecordFailure(Action action)
        {
            try { action(); return "returned"; }
            catch (ArgumentException) { return "panic"; }
        }
    }
}
