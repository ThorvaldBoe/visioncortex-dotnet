using Xunit;

namespace VisionCortex.Tests;

public sealed class SummedAreaTableOverflowTests
{
    [Fact]
    public void Summed_area_accumulation_matches_pinned_u32_overflow_profiles()
    {
        const int width = 16_843_010;
        var image = new ColorImage(width, 1);
        var white = new Color(255, 255, 255);
        for (var x = 0; x < width; x++) image.SetPixel(x, 0, white);

#if DEBUG
        Assert.Throws<OverflowException>(() => SummedAreaTable.FromColorImage(image));
#else
        var table = SummedAreaTable.FromColorImage(image);
        Assert.Equal(254u, table.GetBottomRightSum(width - 1, 0));
#endif
    }
}
