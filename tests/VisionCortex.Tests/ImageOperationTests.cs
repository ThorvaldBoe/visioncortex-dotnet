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
        Assert.Equal("***\n*-*\n", left.Operation(right, static (a, b) => a || b).ToString());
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
}
