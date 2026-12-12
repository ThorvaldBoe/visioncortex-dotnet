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
        Assert.Equal(2, a.DiffAndCount(b));

        a = BinaryImage.FromString("---\n-*-\n---\n");
        b = BinaryImage.FromString("---\n-*-\n---\n");
        Assert.Equal(0, a.DiffAndCount(b));

        a = BinaryImage.FromString("*--\n-*-\n---\n");
        b = BinaryImage.FromString("---\n-*-\n--*\n");
        Assert.Equal(2, a.DiffAndCount(b));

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
        Assert.Equal(16, empty.DiffAndCount(negative));

        var onePixel = BinaryImage.FromString("*--\n---\n---\n");
        Assert.Equal(16, onePixel.DiffAndCount(onePixel.Negative()));
    }
}
