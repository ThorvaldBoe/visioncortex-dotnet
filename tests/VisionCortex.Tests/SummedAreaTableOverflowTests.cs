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
    public void Summed_area_pointer_sized_queries_match_rust_cast_and_overflow_order()
    {
        var image = new ColorImage(1, 1);
        image.SetPixel(0, 0, new(30, 60, 90));
        var table = SummedAreaTable.FromColorImage(image);
        var wrap = (nuint)1 << 32;
        var output = new List<string>
        {
            $"sum-x-cast-wrap={Capture(() => table.GetRegionSum(wrap, 0, 1, 1))}",
            $"sum-x-i32-min-cast={Capture(() => table.GetRegionSum((nuint)1 << 31, 0, 1, 1))}",
            $"sum-x-i32-max-add={Capture(() => table.GetRegionSum(((nuint)1 << 31) - 1, 0, 1, 1))}",
            $"sum-y-i32-min-cast={Capture(() => table.GetRegionSum(0, (nuint)1 << 31, 1, 1))}",
            $"sum-y-i32-max-add={Capture(() => table.GetRegionSum(0, ((nuint)1 << 31) - 1, 1, 1))}",
            $"sum-width-cast-wrap={Capture(() => table.GetRegionSum(0, 0, wrap + 1, 1))}",
            $"sum-height-cast-wrap={Capture(() => table.GetRegionSum(0, 0, 1, wrap + 1))}",
            $"sum-max-cast={Capture(() => table.GetRegionSum(nuint.MaxValue, 0, 1, 1))}",
            $"sum-add-wrap={Capture(() => table.GetRegionSum(nuint.MaxValue, 0, 2, 1))}",
            $"sum-zero-width={Capture(() => table.GetRegionSum(0, 0, 0, 1))}",
            $"mean-area-overflow-bits={CaptureF64Bits(() => table.GetRegionMean(0, 0, wrap + 1, wrap + 1))}"
        };
        foreach (var (width, height) in new (nuint Width, nuint Height)[]
        {
            (nuint.MaxValue, 0), (0, nuint.MaxValue), ((nuint)1 << 32, 0), (0, (nuint)1 << 32)
        })
        {
            var empty = new ColorImage(width, height);
            var emptyTable = SummedAreaTable.FromColorImage(empty);
            output.Add($"empty-sat={width}x{height}|{emptyTable.WidthUSize}x{emptyTable.HeightUSize}|sums={emptyTable.Sums.Count}");
        }
        var actual = string.Join('\n', output) + "\n";
#if DEBUG
        const string fixtureName = "usize-edges-debug.snap";
#else
        const string fixtureName = "usize-edges-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Sat", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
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

    [Fact]
    public void Summed_area_two_dimensional_prefix_overflow_matches_rust_profiles()
    {
        const int side = 4105;
        var image = new ColorImage(side, side);
        var white = new Color(255, 255, 255);
        for (var y = 0; y < side; y++)
        for (var x = 0; x < side; x++) image.SetPixel(x, y, white);

#if DEBUG
        Assert.Throws<OverflowException>(() => SummedAreaTable.FromColorImage(image));
#else
        var table = SummedAreaTable.FromColorImage(image);
        Assert.Equal(2_044_079u, table.GetBottomRightSum(side - 1, side - 1));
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

    private static string CaptureF64Bits(Func<double> operation)
    {
        try { return unchecked((ulong)BitConverter.DoubleToInt64Bits(operation())).ToString("x16", System.Globalization.CultureInfo.InvariantCulture); }
        catch (Exception) { return "panic"; }
    }
}
