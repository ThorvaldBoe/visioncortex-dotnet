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
#if DEBUG
        const string fixtureName = "overflow-debug.snap";
#else
        const string fixtureName = "overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Samplers", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
