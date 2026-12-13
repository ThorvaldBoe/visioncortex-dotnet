using Xunit;

namespace VisionCortex.Tests;

public sealed class PointTests
{
    [Fact]
    public void Point_integer_geometry_and_conversion_match_pinned_source_cases()
    {
        var point = new PointI32(1, 0);
        Assert.Equal(new PointI32(0, 1), point.Rotate90(default, clockwise: true));
        Assert.Equal(new PointI32(0, -1), point.Rotate90(default, clockwise: false));
        Assert.Equal(11, new PointI32(1, 2).Dot(new(3, 4)));
        Assert.Equal(new PointI32(4, 6), new PointI32(1, 2).Translate(new(3, 4)));
        Assert.Equal(new PointF64(-3, 4), new PointI32(-3, 4).ToPointF64());
        IPointType pointValue = new PointF64(3.8, -2.2);
        Assert.Equal(new PointI32(3, -2), pointValue.To<PointI32>());
        Assert.Equal(new PointF64(3, -2), new PointI32(3, -2).To<PointF64>());
        Assert.Equal(new PointUSize(unchecked((nuint)(-3)), 4), new PointI32(-3, 4).ToPointUSize());
        Assert.True(default(PointI32).IsZero);
        Assert.Equal("-3,4", new PointI32(-3, 4).ToSvgString());
        IToSvgString svgPoint = new PointI32(-3, 4);
        Assert.Equal("-3,4", svgPoint.ToSvgString(3));
        Assert.Equal("1.22", NumberFormat.Format(1.21786434, 2));
        Assert.Equal("3", NumberFormat.Format(3, 2));
    }

    [Fact]
    public void Point_float_geometry_conversion_and_svg_precision_match_rust_tests()
    {
        var p = new PointF64(1.21786434, 2.98252586);
        Assert.Equal("1.22,2.98", p.ToSvgString(2));
        IToSvgString svgPoint = p;
        Assert.Equal("1.22,2.98", svgPoint.ToSvgString(2));
        Assert.Equal("1,3", p.ToSvgString(0));
        Assert.Equal("100,150", new PointF64(100, 150).ToSvgString(2));
        Assert.Equal("0.1,0.1", new PointF64(.1, .1).ToSvgString(2));
        Assert.Equal("0,0.1", new PointF64(0, .1).ToSvgString());
        Assert.Equal(new PointI32(2, -2), new PointF64(1.5, -1.5).RoundToPointI32());
        Assert.Equal(new PointI32(1, -1), new PointF64(1.5, -1.5).ToPointI32());
        Assert.Equal(new PointI32(int.MaxValue, int.MinValue), new PointF64(double.PositiveInfinity, double.NegativeInfinity).ToPointI32());
        Assert.Equal(new PointF64(0, 1), new PointF64(1, 0).Rotate(default, Math.PI / 2) with { X = 0 });
        Assert.Equal("0.1,2.5", new PointF32(.1f, 2.5f).ToSvgString());
        Assert.Equal("0.1,2.5", new PointF32(.1f, 2.5f).ToSvgString(2));
        Assert.Equal(default, default(PointF64).Normalized());
        Assert.Equal(new PolarF64(Math.PI / 2, 2), new PointF64(0, 2).ToPolarF64());
        Assert.Throws<ArgumentOutOfRangeException>(() => p.ToSvgString(-1));
    }

    [Fact]
    public void Remaining_point_aliases_support_their_rust_numeric_operations()
    {
        var f = new PointF32(3, 4);
        Assert.Equal(25, f.Dot(f));
        Assert.Equal(5, f.Norm);
        Assert.Equal(new PointF32(.6f, .8f), f.Normalized());
        Assert.Equal(new PolarF32(MathF.Atan2(4, 3), 5), f.ToPolar());
        var rotated = new PointF32(1, 0).Rotate(default, MathF.PI / 2);
        Assert.InRange(rotated.X, -0.000001f, 0.000001f);
        Assert.InRange(rotated.Y, .999999f, 1.000001f);

        Assert.Equal((byte)25, new PointU8(3, 4).Dot(new(3, 4)));
        Assert.Equal(new PointU8(4, 6), new PointU8(1, 2).Translate(new(3, 4)));
        Assert.Equal((nuint)25, new PointUSize(3, 4).Dot(new(3, 4)));
        Assert.Equal(new PointUSize(4, 6), new PointUSize(1, 2).Translate(new(3, 4)));
        Assert.Equal(new PointI32(6, 8), new PointI32(3, 4) * 2);
    }

    [Fact]
    public void Integer_point_overflow_matches_pinned_rust_debug_and_release_profiles()
    {
        var lines = new[]
        {
            $"add={Capture(() => Format(new PointI32(int.MaxValue, 0) + new PointI32(1, 0)))}",
            $"subtract={Capture(() => Format(new PointI32(int.MinValue, 0) - new PointI32(1, 0)))}",
            $"negate={Capture(() => Format(-new PointI32(int.MinValue, 0)))}",
            $"multiply={Capture(() => Format(new PointI32(50_000, 1) * 50_000))}",
            $"dot-product={Capture(() => new PointI32(50_000, 1).Dot(new(50_000, 1)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"dot-sum={Capture(() => new PointI32(32_768, 32_768).Dot(new(32_768, 32_768)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"length-squared={Capture(() => new PointI32(50_000, 1).LengthSquared.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"rotate-subtract={Capture(() => Format(new PointI32(int.MaxValue, 0).Rotate90(new(int.MinValue, 0), clockwise: true)))}",
            $"rotate-negate={Capture(() => Format(new PointI32(0, int.MinValue).Rotate90(default, clockwise: true)))}",
            $"u8-add={Capture(() => (new PointU8(byte.MaxValue, 0) + new PointU8(1, 0)).X.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"u8-subtract={Capture(() => (new PointU8(0, 0) - new PointU8(1, 0)).X.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"u8-multiply={Capture(() => (new PointU8(20, 1) * (byte)20).ToSvgString())}",
            $"u8-dot-product={Capture(() => new PointU8(20, 20).Dot(new(20, 20)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"u8-dot-sum={Capture(() => new PointU8(15, 15).Dot(new(15, 15)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"usize-add={Capture(() => FormatSize(new PointUSize(nuint.MaxValue, 0) + new PointUSize(1, 0)))}",
            $"usize-subtract={Capture(() => FormatSize(new PointUSize(0, 0) - new PointUSize(1, 0)))}",
            $"usize-multiply={Capture(() => FormatSize(new PointUSize((nuint)1 << 32, 1) * ((nuint)1 << 32)))}",
            $"usize-dot-product={Capture(() => new PointUSize((nuint)1 << 32, 1).Dot(new((nuint)1 << 32, 1)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"usize-dot-sum={Capture(() => new PointUSize(3_037_000_500, 3_037_000_500).Dot(new(3_037_000_500, 3_037_000_500)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"path-offset={Capture(PathOffset)}",
            $"path-svg-offset={Capture(() => new PathI32([new(int.MaxValue, 0)]).ToSvgString(false, new(1, 0)))}",
            $"cluster-offset={Capture(ClusterOffset)}",
            $"walker-ahead={Capture(() => Format(PathWalker.AheadOf(new(int.MaxValue, 0), 2)))}",
            $"path-simplify-product={Capture(() => string.Join(';', PathSimplificationAlgorithms.SimplifyRadialDistance(new[] { new PointI32(0, 0), new PointI32(50_000, 0), new PointI32(50_000, 0) }, 1).Select(Format)))}",
            $"path-simplify-sum={Capture(() => string.Join(';', PathSimplificationAlgorithms.SimplifyRadialDistance(new[] { new PointI32(0, 0), new PointI32(32_768, 32_768), new PointI32(32_768, 32_768) }, 1).Select(Format)))}",
            $"circle-coordinate-overflow={Capture(CircleOverflow)}",
        };
#if DEBUG
        const string fixture = "overflow-debug.snap";
#else
        const string fixture = "overflow-release.snap";
#endif
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Points", fixture));
        Assert.Equal(expected, string.Join('\n', lines) + "\n");

        static string Capture(Func<string> operation)
        {
            try { return operation(); }
            catch (OverflowException) { return "panic"; }
        }

        static string Format(PointI32 point) => $"{point.X},{point.Y}";
        static string FormatSize(PointUSize point) => $"{point.X},{point.Y}";
        static string PathOffset()
        {
            var path = new PathI32([new(int.MaxValue, 0)]);
            path.Offset(new(1, 0));
            return Format(path[0]);
        }
        static string ClusterOffset()
        {
            var cluster = new Cluster();
            cluster.Add(new(int.MaxValue, 0));
            cluster.Offset(new(1, 0));
            return $"{Format(cluster.Points[0])}|{cluster.Rect.Left},{cluster.Rect.Top},{cluster.Rect.Right},{cluster.Rect.Bottom}";
        }
        static string CircleOverflow() => $"returned:{ShapeArcs.ApproximateCircle(new(int.MaxValue, 0), 2).Points.Count}";
    }
}
