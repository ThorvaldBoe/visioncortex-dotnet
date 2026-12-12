using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class SkeletonTests
{
    [Fact]
    public void SinglePixelSpeckleIsRemovedAndEmptyStatisticsAreZeroed()
    {
        var skeleton = BinaryImage.FromString("*\n").ToSkeleton();
        Assert.Equal(1, skeleton.Image.Width);
        Assert.Equal(1, skeleton.Image.Height);
        Assert.Equal("-\n", skeleton.Image.ToString());
        Assert.Equal(new SampleStat(0, 0, 0, 0, 0, 0, 0), skeleton.Stat);
    }

    [Fact]
    public void SkeletonNeverAddsPixelsOutsideForegroundAndRespectsU16SpanLimit()
    {
        var source = BinaryImage.FromString("-----\n-***-\n-***-\n-***-\n-----\n");
        var skeleton = new Shape(source).ToSkeleton();
        Assert.Equal(source.Width, skeleton.Image.Width);
        Assert.Equal(source.Height, skeleton.Image.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            Assert.False(skeleton.Image.GetPixel(x, y) && !source.GetPixel(x, y));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BinaryImage(65536, 0).ToSkeleton());
    }
}
