using Xunit;

namespace VisionCortex.Tests;

public sealed class SummedAreaTableOverflowTests
{
    [Fact]
    public void Summed_area_region_coordinate_overflow_matches_rust_profiles()
    {
        var table = SummedAreaTable.FromColorImage(new ColorImage(1, 1));
        var xMinimum = Capture(() => table.GetRegionSum(new(int.MinValue, 0), new(0, 0)));
        var yMinimum = Capture(() => table.GetRegionSum(new(0, int.MinValue), new(0, 0)));
        var meanXMinimum = Capture(() => table.GetRegionMean(new(int.MinValue, 0), new(0, 0)));
        var xMaximum = Capture(() => table.GetRegionSum(int.MaxValue, 0, 1, 1));
        var zeroWidth = Capture(() => table.GetRegionSum(0, 0, 0, 1));
        var zeroHeight = Capture(() => table.GetRegionSum(0, 0, 1, 0));
        Assert.Equal("0", xMaximum);
        Assert.Equal("panic", zeroWidth);
        Assert.Equal("panic", zeroHeight);
#if DEBUG
        Assert.Equal("panic", xMinimum);
        Assert.Equal("panic", yMinimum);
        Assert.Equal("panic", meanXMinimum);
#else
        Assert.Equal("0", xMinimum);
        Assert.Equal("0", yMinimum);
        Assert.Equal("0", meanXMinimum);
#endif
    }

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

    private static string Capture(Func<uint> operation)
    {
        try { return operation().ToString(System.Globalization.CultureInfo.InvariantCulture); }
        catch (Exception) { return "panic"; }
    }

    private static string Capture(Func<double> operation)
    {
        try { return operation().ToString("R", System.Globalization.CultureInfo.InvariantCulture); }
        catch (Exception) { return "panic"; }
    }
}
