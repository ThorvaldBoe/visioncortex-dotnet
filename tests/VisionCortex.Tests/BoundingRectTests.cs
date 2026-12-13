using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class BoundingRectTests
{
    [Fact]
    public void Bounding_rect_i32_overflow_matches_pinned_rust_build_profiles()
    {
        static string Capture(Func<string> operation)
        {
            try { return operation(); }
            catch { return "panic"; }
        }
        static string Rect(BoundingRect value) => $"{value.Left},{value.Top},{value.Right},{value.Bottom}";
        static string ClosestOutsideMax() { var p = new BoundingRect(0, 0, int.MaxValue, 1).ClosestPointOutside(new(int.MaxValue, 0)); return $"{p.X},{p.Y}"; }
        static string ClosestOutsideMin() { var p = new BoundingRect(int.MinValue, 0, int.MinValue + 1, 1).ClosestPointOutside(new(int.MinValue, 0)); return $"{p.X},{p.Y}"; }
        static string ClosestInsideAreaOverflow() { var p = BoundingRect.NewXYWH(0, 0, 50_000, 50_000).ClosestPointInside(new(0, 0)); return $"{p.X},{p.Y}"; }
        var nearMin = new BoundingRect(int.MinValue, int.MinValue, int.MinValue + 4, int.MinValue + 6);
        var nearMax = new BoundingRect(int.MaxValue - 4, int.MaxValue - 6, int.MaxValue, int.MaxValue);
        var minTouching = new BoundingRect(int.MinValue + 4, int.MinValue, int.MinValue + 8, int.MinValue + 6);
        var maxTouching = new BoundingRect(int.MaxValue - 8, int.MaxValue - 6, int.MaxValue - 4, int.MaxValue);
        var toleranceWrapZero = unchecked((nuint)(1UL << 32));
        var toleranceWrapOne = unchecked((nuint)((1UL << 32) + 1));
        var toleranceWrapNegative = unchecked((nuint)((1UL << 32) + (1UL << 31)));

        var lines = new[]
        {
            $"near-min-width={Capture(() => nearMin.Width.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-min-height={Capture(() => nearMin.Height.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-min-area={Capture(() => nearMin.Area.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-min-center={Capture(() => { var p = nearMin.Center; return $"{p.X},{p.Y}"; })}",
            $"near-min-aspect={Capture(() => BitConverter.DoubleToInt64Bits(nearMin.AspectRatio).ToString("x16", System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-min-closest-inside={Capture(() => { var p = nearMin.ClosestPointInside(new(int.MinValue, int.MinValue)); return $"{p.X},{p.Y}"; })}",
            $"near-min-closest-outside={Capture(() => { var p = nearMin.ClosestPointOutside(new(int.MinValue, int.MinValue)); return $"{p.X},{p.Y}"; })}",
            $"near-min-touch-relations={nearMin.Hit(minTouching).ToString().ToLowerInvariant()},{nearMin.Intersect(minTouching).ToString().ToLowerInvariant()},{nearMin.Contains(minTouching).ToString().ToLowerInvariant()}",
            $"near-max-width={Capture(() => nearMax.Width.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-max-height={Capture(() => nearMax.Height.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-max-area={Capture(() => nearMax.Area.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-max-center={Capture(() => { var p = nearMax.Center; return $"{p.X},{p.Y}"; })}",
            $"near-max-aspect={Capture(() => BitConverter.DoubleToInt64Bits(nearMax.AspectRatio).ToString("x16", System.Globalization.CultureInfo.InvariantCulture))}",
            $"near-max-closest-inside={Capture(() => { var p = nearMax.ClosestPointInside(new(int.MaxValue, int.MaxValue)); return $"{p.X},{p.Y}"; })}",
            $"near-max-closest-outside={Capture(() => { var p = nearMax.ClosestPointOutside(new(int.MaxValue, int.MaxValue)); return $"{p.X},{p.Y}"; })}",
            $"near-max-touch-relations={nearMax.Hit(maxTouching).ToString().ToLowerInvariant()},{nearMax.Intersect(maxTouching).ToString().ToLowerInvariant()},{nearMax.Contains(maxTouching).ToString().ToLowerInvariant()}",
            $"width={Capture(() => new BoundingRect(int.MinValue, 0, int.MaxValue, 1).Width.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"area={Capture(() => BoundingRect.NewXYWH(0, 0, 50_000, 50_000).Area.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"center={Capture(() => { var p = new BoundingRect(int.MaxValue - 1, 0, int.MaxValue, 1).Center; return $"{p.X},{p.Y}"; })}",
            $"new-xywh={Capture(() => Rect(BoundingRect.NewXYWH(int.MaxValue, 0, 1, 1)))}",
            $"add-xy={Capture(() => { var value = default(BoundingRect); value.AddXY(int.MaxValue, 0); return Rect(value); })}",
            $"translate={Capture(() => { var value = new BoundingRect(int.MaxValue - 1, 0, int.MaxValue, 1); value.Translate(new(1, 0)); return Rect(value); })}",
            $"aspect-doubled={Capture(() => BoundingRect.NewXYWH(0, 0, 1 << 30, 1).AspectRatioDoubled.ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"average-width-wide={Capture(() => BoundingRectHelpers.AverageWidth([BoundingRect.NewXYWH(0, 0, 1_500_000_000, 1), BoundingRect.NewXYWH(0, 0, 1_500_000_000, 1)]).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"stat-wide={Capture(() => { var stat = BoundStat.Calculate(new[] { BoundingRect.NewXYWH(0, 0, 1_500_000_000, 1), BoundingRect.NewXYWH(0, 0, 1_500_000_000, 1) }); return $"{stat.AverageArea},{stat.AverageWidth},{stat.AverageHeight},{stat.MinWidth},{stat.MinHeight}"; })}",
            $"stat-area-sum-overflow={Capture(() => { var rect = BoundingRect.NewXYWH(0, 0, 50_000, 40_000); var stat = BoundStat.Calculate(new[] { rect, rect }); return $"{stat.AverageArea},{stat.AverageWidth},{stat.AverageHeight},{stat.MinWidth}"; })}",
            $"average-height-wide={Capture(() => BoundingRectHelpers.AverageHeight([BoundingRect.NewXYWH(0, 0, 1, 1_500_000_000), BoundingRect.NewXYWH(0, 0, 1, 1_500_000_000)]).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"stat-height-wide={Capture(() => { var rect = BoundingRect.NewXYWH(0, 0, 1, 1_500_000_000); var stat = BoundStat.Calculate(new[] { rect, rect }); return $"{stat.AverageArea},{stat.AverageWidth},{stat.AverageHeight},{stat.MinWidth},{stat.MinHeight}"; })}",
            $"stat-area-overflow={Capture(() => { var stat = BoundStat.Calculate(new[] { BoundingRect.NewXYWH(0, 0, 50_000, 50_000) }); return $"{stat.AverageArea},{stat.AverageWidth},{stat.AverageHeight}"; })}",
            $"expand={Capture(() => Rect(BoundingRectHelpers.Expand(BoundingRect.NewXYWH(0, 0, 1, 1), int.MaxValue, 0)))}",
            $"squared-distance-product={Capture(() => new BoundingRect(0, 0, 1, 1).SquaredDistance(new(50_000, 0, 50_001, 1)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"squared-distance-sum={Capture(() => default(BoundingRect).SquaredDistance(new(32_768, 32_768, 32_768, 32_768)).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"closest-outside-max={Capture(ClosestOutsideMax)}",
            $"closest-outside-min={Capture(ClosestOutsideMin)}",
            $"closest-inside-area-overflow={Capture(ClosestInsideAreaOverflow)}",
            $"boundary-tolerance-cast={Capture(() => new BoundingRect(0, 0, 10, 10).HavePointOnBoundary(new(0, 0), nuint.MaxValue).ToString().ToLowerInvariant())}",
            $"boundary-tolerance-usize-wrap-zero={Capture(() => new BoundingRect(0, 0, 10, 10).HavePointOnBoundary(new(0, 11), toleranceWrapZero).ToString().ToLowerInvariant())}",
            $"boundary-tolerance-usize-wrap-one={Capture(() => new BoundingRect(0, 0, 10, 10).HavePointOnBoundary(new(0, 11), toleranceWrapOne).ToString().ToLowerInvariant())}",
            $"boundary-tolerance-usize-wrap-negative={Capture(() => new BoundingRect(0, 0, 10, 10).HavePointOnBoundary(new(0, 11), toleranceWrapNegative).ToString().ToLowerInvariant())}",
            $"boundary-or-inside-tolerance-usize-wrap-one={Capture(() => new BoundingRect(0, 0, 10, 10).HavePointOnBoundaryOrInside(new(0, 11), toleranceWrapOne).ToString().ToLowerInvariant())}",
            $"boundary-tolerance-overflow={Capture(() => new BoundingRect(0, int.MinValue, 10, int.MinValue + 10).HavePointOnBoundary(new(0, int.MinValue), 1).ToString().ToLowerInvariant())}"
        };
        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "overflow-debug.snap";
#else
        const string fixtureName = "overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Bounds", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void IntegerRectMatchesPinnedGeometryAndBoundaryTraversal()
    {
        var rect = BoundingRect.NewXYWH(0, 0, 5, 6);
        Assert.Equal(new PointI32(2, 3), rect.Center);
        Assert.Equal(4, BoundingRect.NewXYWH(0, 0, 2, 1).AspectRatioDoubled);
        Assert.Equal(new PointI32(1, 1), rect.ClosestPointInside(new(0, 0)));
        Assert.Equal(new PointI32(-1, -1), rect.ClosestPointOutside(new(0, 0)));

        var clockwise = rect.BoundaryPointsFrom(new(0, 0), true);
        Assert.Equal(22, clockwise.Count);
        Assert.Equal(new PointI32(0, 0), clockwise[0]);
        Assert.Equal(new PointI32(1, 0), clockwise[1]);
        Assert.Equal(new PointI32(0, 1), clockwise[^1]);
        var counterclockwise = rect.BoundaryPointsFrom(new(5, 6), false);
        Assert.Equal(22, counterclockwise.Count);
        Assert.Equal(new PointI32(5, 6), counterclockwise[0]);
        Assert.Equal(new PointI32(5, 5), counterclockwise[1]);
        Assert.Equal(new PointI32(4, 6), counterclockwise[^1]);
    }

    [Fact]
    public void FloatingBoundsFloorCeilAndMergeLikePinnedSource()
    {
        var empty = BoundingRectF64.Empty;
        Assert.True(empty.IsEmpty);
        empty.AddPoint(new(1.25, -2.5));
        empty.AddPoint(new(3.1, 4.01));
        Assert.Equal(new BoundingRect(1, -3, 4, 5), empty.ToRect());
        var other = BoundingRectF64.NewXYWH(-1.1, 0.25, 0.3, 1.0);
        empty.Merge(other);
        Assert.Equal(new BoundingRect(-2, -3, 4, 5), empty.ToRect());
        Assert.Equal(4.2, empty.Width, 10);
    }

    [Fact]
    public void BoundAggregatesAndExpansionPreserveExpectedGrouping()
    {
        var a = BoundingRect.NewXYWH(1, 1, 1, 1);
        var b = BoundingRect.NewXYWH(3, 3, 1, 1);
        Assert.Equal(new BoundingRect(1, 1, 4, 4), BoundingRectHelpers.EnclosingBound([a, b]));
        Assert.Equal(1, BoundingRectHelpers.AverageWidth(new[] { a, b }));
        Assert.Equal(new BoundStat(1, 1, 1, 1, 1), BoundStat.Calculate(new[] { a, b }));
        Assert.Equal(new BoundingRect(-1, 0, 4, 3), BoundingRectHelpers.Expand(a, 2, 1));
        var groups = BoundingRectHelpers.MergeExpand(new[] { a, b }, 1, 1);
        Assert.Single(groups);
        Assert.Equal(new[] { b, a }, groups[0]);
        Assert.Throws<DivideByZeroException>(() => BoundStat.Calculate(Array.Empty<BoundingRect>()));
    }

    [Fact]
    public void BoundaryContainmentAndOverlapRulesMatchPinnedSourceCases()
    {
        var rect = BoundingRect.NewXYWH(0, 0, 5, 6);
        Assert.True(rect.HavePointOnBoundary(new(0, 0)));
        Assert.True(rect.HavePointOnBoundary(new(5, 6)));
        Assert.False(rect.HavePointOnBoundary(new(1, 1)));
        Assert.True(rect.HavePointOnBoundary(new(-2, 0), 2));
        Assert.False(rect.HavePointOnBoundary(new(-2, 1), 2));
        Assert.True(rect.HavePointInside(new(1, 1)));
        Assert.False(rect.HavePointInside(new(0, 1)));
        Assert.True(rect.HavePointOnBoundaryOrInside(new(0, 1), 0));

        var outer = BoundingRect.NewXYWH(0, 0, 4, 4);
        var inner = BoundingRect.NewXYWH(0, 0, 2, 2);
        Assert.True(outer.Contains(inner));
        Assert.False(inner.Contains(outer));
        Assert.True(outer.Contains(outer));
        Assert.False(outer.Intersect(inner));
        Assert.False(outer.Intersect(outer));
        Assert.True(outer.Hit(BoundingRect.NewXYWH(4, 4, 2, 2)));
        Assert.True(outer.Intersect(BoundingRect.NewXYWH(4, 4, 2, 2)));
        Assert.False(outer.Hit(BoundingRect.NewXYWH(5, 5, 1, 1)));
        Assert.False(outer.Intersect(BoundingRect.NewXYWH(5, 5, 1, 1)));

        var clipped = BoundingRect.NewXYWH(1, 1, 3, 3);
        clipped.Clip(BoundingRect.NewXYWH(0, 0, 3, 3));
        Assert.Equal(BoundingRect.NewXYWH(1, 1, 2, 2), clipped);
    }

    [Fact]
    public void BoundsAndAggregatesMatchFullPinnedRustGeometryAndFailureOutputs()
    {
        static string Rect(BoundingRect rect) => $"{rect.Left},{rect.Top},{rect.Right},{rect.Bottom}";
        static string Point(PointI32 point) => $"{point.X},{point.Y}";
        static string Bits(double value) => BitConverter.DoubleToUInt64Bits(value).ToString("x16", System.Globalization.CultureInfo.InvariantCulture);

        var rects = new[]
        {
            BoundingRect.NewXYWH(-2, 1, 5, 4),
            BoundingRect.NewXYWH(4, 0, 3, 2),
            BoundingRect.NewXYWH(4, 4, 1, 1),
            BoundingRect.NewXYWH(-4, -1, 1, 1),
            default(BoundingRect),
        };
        var lines = new List<string>();
        for (var i = 0; i < rects.Length; i++)
        {
            var rect = rects[i];
            lines.Add($"rect|{i}|{Rect(rect)}|{rect.Width}|{rect.Height}|{rect.Area}|{rect.IsEmpty.ToString().ToLowerInvariant()}|{Point(rect.Center)}|{Rect(BoundingRectHelpers.Expand(rect, 1, 2))}");
            lines.Add($"aspect|{i}|{Bits(rect.AspectRatio)}|{CaptureI32(() => rect.AspectRatioDoubled)}");
            lines.Add($"square|{i}|{Rect(rect.Squared())}");
        }
        var zeroWidth = new BoundingRect(1, 0, 1, 3);
        var reversed = new BoundingRect(4, 3, 1, 1);
        lines.Add($"aspect-edge|zero-width|{Bits(zeroWidth.AspectRatio)}|{CaptureI32(() => zeroWidth.AspectRatioDoubled)}");
        lines.Add($"aspect-edge|reversed|{Bits(reversed.AspectRatio)}|{CaptureI32(() => reversed.AspectRatioDoubled)}");

        var randomState = 0xB0A1D5UL ^ 0x9E3779B97F4A7C15UL;
        ulong NextRandom()
        {
            randomState = unchecked(randomState * 6364136223846793005UL + 1442695040888963407UL);
            return randomState;
        }
        int RandomRange(int lower, int upper) => lower + (int)(NextRandom() % (uint)(upper - lower));
        var randomRects = new List<BoundingRect>();
        for (var i = 0; i < 128; i++)
        {
            var rect = BoundingRect.NewXYWH(RandomRange(-100, 100), RandomRange(-100, 100), RandomRange(-8, 24), RandomRange(-8, 24));
            randomRects.Add(rect);
            lines.Add($"random-rect|{i}|{Rect(rect)}|{rect.Width}|{rect.Height}|{rect.Area}|{Point(rect.Center)}|{rect.IsEmpty.ToString().ToLowerInvariant()}|{Bits(rect.AspectRatio)}|{CaptureI32(() => rect.AspectRatioDoubled)}|{Rect(BoundingRectHelpers.Expand(rect, 2, 3))}");
        }
        for (var i = 0; i < randomRects.Count; i++)
        for (var j = 0; j < randomRects.Count; j++)
        {
            var a = randomRects[i];
            var b = randomRects[j];
            lines.Add($"random-pair|{i}|{j}|{a.Hit(b).ToString().ToLowerInvariant()}/{a.Intersect(b).ToString().ToLowerInvariant()}/{a.Contains(b).ToString().ToLowerInvariant()}");
        }

        var wideRandomState = 0xD1FF_E2E0_2026_1201UL;
        ulong NextWideRandom()
        {
            wideRandomState = unchecked(wideRandomState * 6364136223846793005UL + 1442695040888963407UL);
            return wideRandomState;
        }
        var wideRects = new List<BoundingRect>();
        for (var i = 0; i < 96; i++)
        {
            var rect = new BoundingRect(unchecked((int)NextWideRandom()), unchecked((int)NextWideRandom()),
                unchecked((int)NextWideRandom()), unchecked((int)NextWideRandom()));
            wideRects.Add(rect);
            lines.Add($"wide-rect|{i}|{Rect(rect)}|{Capture(() => rect.Width)}|{Capture(() => rect.Height)}|{Capture(() => rect.Area)}|{Capture(() => Point(rect.Center))}|{Capture(() => Bits(rect.AspectRatio))}|{Capture(() => rect.AspectRatioDoubled)}|{Capture(() => Rect(BoundingRectHelpers.Expand(rect, 2, 3)))}|{Capture(() => Rect(rect.Squared()))}|{Capture(() => Point(rect.ClosestPointInside(new(rect.Left, rect.Top))))}|{Capture(() => Point(rect.ClosestPointOutside(new(rect.Right, rect.Bottom))))}");
        }
        for (var i = 0; i < wideRects.Count; i++)
        for (var j = 0; j < wideRects.Count; j++)
        {
            var a = wideRects[i];
            var b = wideRects[j];
            lines.Add($"wide-pair|{i}|{j}|{a.Hit(b).ToString().ToLowerInvariant()}/{a.Intersect(b).ToString().ToLowerInvariant()}/{a.Contains(b).ToString().ToLowerInvariant()}");
        }

        var relationships = new List<string>();
        foreach (var a in rects)
        foreach (var b in rects)
            relationships.Add($"{a.Hit(b).ToString().ToLowerInvariant()}/{a.Intersect(b).ToString().ToLowerInvariant()}/{a.Contains(b).ToString().ToLowerInvariant()}");
        lines.Add($"pairwise|{string.Join(',', relationships)}");

        var r = rects[0];
        var boundary = r.BoundaryPointsFrom(new(r.Left, r.Top), true);
        lines.Add($"boundary|{string.Join(';', boundary.Select(Point))}");
        foreach (var (name, rect) in new[]
        {
            ("point", BoundingRect.NewXYWH(0, 0, 0, 0)),
            ("vertical", BoundingRect.NewXYWH(0, 0, 0, 2)),
            ("horizontal", BoundingRect.NewXYWH(0, 0, 2, 0)),
            ("unit", BoundingRect.NewXYWH(0, 0, 1, 1)),
        })
        {
            lines.Add($"boundary-degenerate|{name}|{CaptureBoundary(rect)}");
        }
        lines.Add($"closest|{Point(r.ClosestPointInside(new(r.Left, r.Top)))}|{Point(r.ClosestPointOutside(new(r.Left, r.Top)))}");

        var stat = BoundStat.Calculate(rects[..4]);
        lines.Add($"stats|{stat.AverageArea},{stat.AverageWidth},{stat.AverageHeight},{stat.MinWidth},{stat.MinHeight}");
        lines.Add($"averages|{BoundingRectHelpers.AverageWidth(rects[..4])},{BoundingRectHelpers.AverageHeight(rects[..4])}");
        lines.Add($"enclosing|{Rect(BoundingRectHelpers.EnclosingBound(rects[..4]))}|{Rect(BoundingRectHelpers.EnclosingBound(Array.Empty<BoundingRect>()))}");
        var groups = BoundingRectHelpers.MergeExpand(rects[..4], 1, 1);
        lines.Add($"groups|{string.Join('/', groups.Select(group => string.Join('~', group.Select(Rect))))}");

        var floating = BoundingRectF64.Empty;
        floating.AddPoint(new(1.25, -2.5));
        floating.AddPoint(new(3.1, 4.01));
        floating.Merge(BoundingRectF64.NewXYWH(-1.1, .25, .3, 1.0));
        lines.Add($"float|{Bits(floating.LeftTop.X)}|{Bits(floating.LeftTop.Y)}|{Bits(floating.RightBottom.X)}");
        var floatRect = floating.ToRect();
        lines.Add($"float-values|{Bits(floating.RightBottom.Y)}|{Bits(floating.Width)}|{Bits(floating.Height)}|{floatRect.Left}|{floatRect.Top}|{floatRect.Right},{floatRect.Bottom}");
        var extreme = new BoundingRectF64(new(double.NegativeInfinity, double.NaN), new(double.PositiveInfinity, double.NaN)).ToRect();
        lines.Add($"float-cast-edge|{Rect(extreme)}");

        lines.Add($"empty-average|{RecordFailure(() => BoundingRectHelpers.AverageWidth(Array.Empty<BoundingRect>()))}");
        lines.Add($"invalid-closest|{RecordFailure(() => r.ClosestPointInside(new(0, 0)))}");
        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "full-output.snap";
#else
        const string fixtureName = "full-output-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Bounds", fixtureName)).Replace("\r\n", "\n");
        var expectedLines = fixture.Split('\n');
        var actualLines = actual.Split('\n');
        Assert.Equal(expectedLines.Length, actualLines.Length);
        for (var i = 0; i < expectedLines.Length; i++) Assert.True(expectedLines[i] == actualLines[i], $"Line {i}: expected '{expectedLines[i]}'; actual '{actualLines[i]}'");

        static string RecordFailure(Action action)
        {
            try { action(); return "returned"; }
            catch (ArgumentException) { return "panic"; }
            catch (DivideByZeroException) { return "panic"; }
        }

        static string CaptureI32(Func<int> action)
        {
            try { return action().ToString(System.Globalization.CultureInfo.InvariantCulture); }
            catch (DivideByZeroException) { return "panic"; }
            catch (OverflowException) { return "panic"; }
        }

        static string Capture<T>(Func<T> action)
        {
            try { var value = action(); return value is null ? "null" : value.ToString()!; }
            catch { return "panic"; }
        }

        static string CaptureBoundary(BoundingRect rect)
        {
            try { return string.Join(';', rect.BoundaryPointsFrom(new(rect.Left, rect.Top), true).Select(Point)); }
            catch (ArgumentException) { return "panic"; }
            catch (OverflowException) { return "panic"; }
        }
    }
}
