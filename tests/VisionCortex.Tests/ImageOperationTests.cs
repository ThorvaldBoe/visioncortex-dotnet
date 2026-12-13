using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ImageOperationTests
{
    [Fact]
    public void BitwiseSetOperationsAndUserOperationCompareCompleteMasks()
    {
        var left = BinaryImage.FromString("*-*\n--*\n");
        var right = BinaryImage.FromString("-**\n*--\n");
        Assert.Equal("**-\n*-*\n", left.Diff(right).ToString());
        Assert.Equal("***\n*-*\n", left.Union(right).ToString());
        Assert.Equal("--*\n---\n", left.Intersect(right).ToString());
        Assert.Equal("***\n*-*\n", left.PixelOperation(right, static (a, b) => a || b).ToString());
        Assert.Throws<ArgumentException>(() => left.Union(new BinaryImage(1, 1)));
    }

    [Fact]
    public void CircularStrokeMatchesPinnedOffsetAndBrushLoopBounds()
    {
        var pixel = BinaryImage.FromString("*\n");
        Assert.Equal("----\n-*--\n----\n----\n", pixel.Stroke(3).ToString());
        Assert.Equal("-----\n-***-\n-***-\n-***-\n-----\n", pixel.Stroke(4).ToString());
        Assert.Equal("-\n", pixel.Stroke(0).ToString());
    }

    [Fact]
    public void BitVec_byte_operations_preserve_padding_and_negative_inverts_it()
    {
        var source = BinaryImage.FromString("*--\n---\n---\n");
        var inverted = source.Negative();
        Assert.Equal("-**\n***\n***\n", inverted.ToString());
        Assert.Equal(16, inverted.Pixels.Count);
        Assert.Equal(15UL, inverted.Area);

        var zeros = new BinaryImage(3, 3);
        Assert.Equal(16, source.Diff(zeros).Pixels.Count);
        Assert.Equal(16, source.Union(zeros).Pixels.Count);
        Assert.Equal(16, source.Intersect(zeros).Pixels.Count);

        var allBits = source.Operation(zeros, static (_, _) => byte.MaxValue);
        Assert.Equal(16, allBits.Pixels.Count);
        Assert.Equal(16UL, allBits.Area);
        Assert.Equal("***\n***\n***\n", allBits.ToString());
    }

    [Fact]
    public void Upstream_diff_count_and_negative_image_fixtures_match_all_visible_pixels()
    {
        var a = BinaryImage.FromString("*-\n--\n");
        var b = BinaryImage.FromString("--\n-*");
        Assert.Equal((nuint)2, a.DiffAndCount(b));

        a = BinaryImage.FromString("---\n-*-\n---\n");
        b = BinaryImage.FromString("---\n-*-\n---\n");
        Assert.Equal((nuint)0, a.DiffAndCount(b));

        a = BinaryImage.FromString("*--\n-*-\n---\n");
        b = BinaryImage.FromString("---\n-*-\n--*\n");
        Assert.Equal((nuint)2, a.DiffAndCount(b));

        a = BinaryImage.FromString("*-*\n-*-\n*-*\n");
        Assert.Equal("-*-\n*-*\n-*-\n", a.Negative().ToString());
        Assert.Equal(16, a.Negative().Pixels.Count);
        Assert.Equal(11UL, a.Negative().Area);
    }

    [Fact]
    public void Diff_and_count_includes_the_packed_bitvec_padding_bits()
    {
        var empty = new BinaryImage(3, 3);
        var negative = empty.Negative();
        Assert.Equal((nuint)16, empty.DiffAndCount(negative));

        var onePixel = BinaryImage.FromString("*--\n---\n---\n");
        Assert.Equal((nuint)16, onePixel.DiffAndCount(onePixel.Negative()));
    }

    [Fact]
    public void Empty_binary_image_operations_preserve_native_dimensions()
    {
        foreach (var (width, height) in new (nuint Width, nuint Height)[]
        {
            (nuint.MaxValue, 0), (0, nuint.MaxValue), ((nuint)1 << 32, 0)
        })
        {
            var left = new BinaryImage(width, height);
            var right = new BinaryImage(width, height);
            var negative = left.Negative();
            var diff = left.Diff(right);
            Assert.Equal(width, negative.WidthUSize);
            Assert.Equal(height, negative.HeightUSize);
            Assert.Empty(negative.Pixels);
            Assert.Equal(width, diff.WidthUSize);
            Assert.Equal(height, diff.HeightUSize);
            Assert.Empty(diff.Pixels);
            Assert.Equal((nuint)0, left.DiffAndCount(right));
            Assert.Empty(left.Union(right).Pixels);
            Assert.Empty(left.Intersect(right).Pixels);
        }
    }

    [Fact]
    public void Seeded_full_byte_operations_match_pinned_rust_outputs()
    {
        static string Bytes(BinaryImage image)
        {
            var bytes = new byte[(image.Pixels.Count + 7) / 8];
            for (var i = 0; i < image.Pixels.Count; i++)
                if (image.Pixels[i]) bytes[i >> 3] |= (byte)(1 << (7 - (i & 7)));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        static string Mask(BinaryImage image) => image.ToString().Replace("\r", "").Replace('\n', '/').TrimEnd('/');
        static BinaryImage Make(int width, int height, int testCase, int salt)
        {
            var image = new BinaryImage(width, height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                if ((x * 17 + y * 31 + testCase * 13 + x * y + salt) % 11 < 5)
                    image.SetPixel(x, y, true);
            return image;
        }

        var lines = new List<string>();
        for (var testCase = 0; testCase < 96; testCase++)
        {
            var width = testCase % 32;
            var height = testCase * 7 % 19;
            var left = Make(width, height, testCase, 0);
            var right = Make(width, height, testCase, 4);
            var negative = left.Negative();
            var diff = left.Diff(right);
            var union = left.Union(right);
            var intersect = left.Intersect(right);
            lines.Add($"{testCase}|{width}x{height}|left={Bytes(left)}|{Mask(left)}|right={Bytes(right)}|{Mask(right)}|negative={Bytes(negative)}|{Mask(negative)}|diff={Bytes(diff)}|{Mask(diff)}|union={Bytes(union)}|{Mask(union)}|intersect={Bytes(intersect)}|{Mask(intersect)}|count={left.DiffAndCount(right)}");
        }

        foreach (var (width, height) in new (nuint Width, nuint Height)[]
        {
            (nuint.MaxValue, 0), (0, nuint.MaxValue), ((nuint)1 << 32, 0)
        })
        {
            var left = new BinaryImage(width, height);
            var right = new BinaryImage(width, height);
            var negative = left.Negative();
            var diff = left.Diff(right);
            lines.Add($"native-empty={width}x{height}|negative={negative.WidthUSize}x{negative.HeightUSize}:{Bytes(negative)}|diff={diff.WidthUSize}x{diff.HeightUSize}:{Bytes(diff)}|count={left.DiffAndCount(right)}");
            if (height == 0)
            {
                var stroke = left.Stroke(0);
                lines.Add($"native-empty-stroke={stroke.WidthUSize}x{stroke.HeightUSize}|pixels={(stroke.Pixels.Count + 7) / 8}");
            }
        }

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", "operations-random.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
