using Xunit;

namespace VisionCortex.Tests;

public sealed class GrayscaleSamplerOverflowTests
{
    [Fact]
    public void Large_black_region_sum_matches_pinned_u32_overflow_profiles()
    {
        const int size = 4105;
        var sampler = new GrayscaleSampler(new ColorImage(size, size), size);
        string actual;
        try { actual = $"sample={sampler.Sample(0, 0, size, size)}\n"; }
        catch (OverflowException) { actual = "sample=panic\n"; }
        var tiny = new BinaryImage(1, 1);
        tiny.SetPixel(0, 0, true);
        try
        {
            var wideCrop = BinaryImageSampler.ResampleSquareImage(tiny, new BoundingRect(0, 0, int.MaxValue, int.MaxValue), 3);
            var mask = string.Concat(Enumerable.Range(0, 3).SelectMany(y => Enumerable.Range(0, 3).Select(x => wideCrop.GetPixel(x, y) ? '*' : '-')));
            actual += $"wide-crop={mask}\n";
        }
        catch (OverflowException) { actual += "wide-crop=panic\n"; }
        var destination = new BinaryImage(3, 3);
        try
        {
            BinaryImageSampler.ResampleImageWithCropToImage(tiny, new BoundingRect(0, 0, int.MaxValue, int.MaxValue), destination, new BoundingRect(0, 0, 3, 3));
            var mask = string.Concat(Enumerable.Range(0, 3).SelectMany(y => Enumerable.Range(0, 3).Select(x => destination.GetPixel(x, y) ? '*' : '-')));
            actual += $"wide-source={mask}\n";
        }
        catch (OverflowException) { actual += "wide-source=panic\n"; }
#if DEBUG
        const string fixtureName = "overflow-debug.snap";
#else
        const string fixtureName = "overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Samplers", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
