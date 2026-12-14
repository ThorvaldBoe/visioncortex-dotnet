using VisionCortex;
using VisionCortex.PolyPartition;
using Xunit;

namespace VisionCortex.Tests;

/// <summary>Port of the pinned Rust polygon render-equivalence test with the same seed and thresholds.</summary>
public sealed class PolygonRandomizedParityTests
{
    private const int Canvas = 320;

    [Fact]
    public void Three_triangulators_tile_two_hundred_pinned_random_simple_polygons()
    {
        var rng = new Lcg(0xC0FFEE);
        for (var iteration = 0; iteration < 200; iteration++)
        {
            var polygon = RandomSimplePolygon(rng);
            var count = polygon.PointCount;
            var ear = EarClipping.TriangulateAll([polygon]).Value!;
            var monotone = MonotonePartitioning.TriangulateAll([polygon]).Value!;
            var optimal = OptimalTriangulation.TriangulateAll([polygon]).Value!;

            Assert.Equal(count - 2, ear.Count);
            Assert.Equal(count - 2, monotone.Count);
            Assert.Equal(count - 2, optimal.Count);

            var earImage = RenderTriangles(ear);
            var monotoneImage = RenderTriangles(monotone);
            var optimalImage = RenderTriangles(optimal);
            var reference = RenderEvenOdd(polygon.Props.Points);
            Assert.True(Area(earImage) > 0, $"iteration {iteration}: empty ear-clipping raster");
            Assert.True(IoU(earImage, monotoneImage) >= .99, $"iteration {iteration}: ear/monotone IoU {IoU(earImage,monotoneImage):F4}");
            Assert.True(IoU(earImage, optimalImage) >= .99, $"iteration {iteration}: ear/optimal IoU {IoU(earImage,optimalImage):F4}");
            Assert.True(IoU(earImage, reference) >= .90, $"iteration {iteration}: ear/even-odd IoU {IoU(earImage,reference):F4}");
            Assert.True(IoU(monotoneImage, reference) >= .90, $"iteration {iteration}: monotone/even-odd IoU {IoU(monotoneImage,reference):F4}");
            Assert.True(IoU(optimalImage, reference) >= .90, $"iteration {iteration}: optimal/even-odd IoU {IoU(optimalImage,reference):F4}");
        }
    }

    [Fact]
    public void Random_and_high_vertex_polygons_match_every_triangulation_coordinate_bit()
    {
        static string Bits(double value) => unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16");
        static void EmitPolygon(string name, Polygon polygon, List<string> lines)
        {
            var points = string.Concat(polygon.Props.Points.Select(p => $" {Bits(p.X)},{Bits(p.Y)}"));
            lines.Add($"{name} n={polygon.NumPoints}{points}");
        }
        static void EmitGroup(string name, IReadOnlyList<Polygon> polygons, List<string> lines)
        {
            lines.Add($"[{name}] count={polygons.Count}");
            for (var index = 0; index < polygons.Count; index++) EmitPolygon($"poly={index}", polygons[index], lines);
        }
        static void EmitOutcome(string name, PolygonResult<IReadOnlyList<Polygon>> result, List<string> lines)
        {
            if (result.IsOk) EmitGroup(name, result.Value!, lines);
            else lines.Add($"[{name}] error={System.Text.Json.JsonSerializer.Serialize(result.Error)}");
        }

        var rng = new Lcg(0xC0FFEE);
        var lines = new List<string>();
        for (var iteration = 0; iteration < 500; iteration++)
        {
            var polygon = RandomSimplePolygon(rng);
            lines.Add($"[iter={iteration:00}]");
            EmitPolygon("input", polygon, lines);
            EmitOutcome("ear", EarClipping.TriangulateAll([polygon]), lines);
            EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([polygon]), lines);
            EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([polygon]), lines);
        }

        const int half = 32;
        const int height = half * half + 1;
        var highVertexPoints = new List<PointF64>();
        for (var x = -half; x <= half; x++) highVertexPoints.Add(new(x, height - x * x));
        for (var x = half; x >= -half; x--) highVertexPoints.Add(new(x, x * x - height));
        var highVertexPolygon = Polygon.FromPointsAndIsHole(highVertexPoints, false);
        highVertexPolygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[high-vertex-count] n={highVertexPolygon.NumPoints}");
        EmitPolygon("input", highVertexPolygon, lines);
        EmitGroup("ear", EarClipping.TriangulateAll([highVertexPolygon]).Value!, lines);
        EmitGroup("monotone", MonotonePartitioning.TriangulateAll([highVertexPolygon]).Value!, lines);
        EmitGroup("optimal", OptimalTriangulation.TriangulateAll([highVertexPolygon]).Value!, lines);

        const int higherHalf = 64;
        const int higherHeight = higherHalf * higherHalf + 1;
        var higherVertexPoints = new List<PointF64>();
        for (var x = -higherHalf; x <= higherHalf; x++) higherVertexPoints.Add(new(x, higherHeight - x * x));
        for (var x = higherHalf; x >= -higherHalf; x--) higherVertexPoints.Add(new(x, x * x - higherHeight));
        var higherVertexPolygon = Polygon.FromPointsAndIsHole(higherVertexPoints, false);
        higherVertexPolygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[higher-vertex-count] n={higherVertexPolygon.NumPoints}");
        EmitPolygon("input", higherVertexPolygon, lines);
        EmitGroup("ear", EarClipping.TriangulateAll([higherVertexPolygon]).Value!, lines);
        EmitGroup("monotone", MonotonePartitioning.TriangulateAll([higherVertexPolygon]).Value!, lines);
        EmitGroup("optimal", OptimalTriangulation.TriangulateAll([higherVertexPolygon]).Value!, lines);

        const int largeHalf = 128;
        const int largeHeight = largeHalf * largeHalf + 1;
        var largeVertexPoints = new List<PointF64>();
        for (var x = -largeHalf; x <= largeHalf; x++) largeVertexPoints.Add(new(x, largeHeight - x * x));
        for (var x = largeHalf; x >= -largeHalf; x--) largeVertexPoints.Add(new(x, x * x - largeHeight));
        var largeVertexPolygon = Polygon.FromPointsAndIsHole(largeVertexPoints, false);
        largeVertexPolygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[large-vertex-count] n={largeVertexPolygon.NumPoints}");
        EmitPolygon("input", largeVertexPolygon, lines);
        EmitGroup("ear", EarClipping.TriangulateAll([largeVertexPolygon]).Value!, lines);
        EmitGroup("monotone", MonotonePartitioning.TriangulateAll([largeVertexPolygon]).Value!, lines);
        EmitGroup("optimal", OptimalTriangulation.TriangulateAll([largeVertexPolygon]).Value!, lines);

        const int above643Half = 322;
        const int above643Height = above643Half * above643Half + 1;
        var above643Points = new List<PointF64>();
        for (var x = -above643Half; x <= above643Half; x++) above643Points.Add(new(x, above643Height - x * x));
        for (var x = above643Half; x >= -above643Half; x--) above643Points.Add(new(x, x * x - above643Height));
        var above643Polygon = Polygon.FromPointsAndIsHole(above643Points, false);
        above643Polygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[above-643-vertex-count] n={above643Polygon.NumPoints}");
        EmitPolygon("input", above643Polygon, lines);
        EmitOutcome("ear", EarClipping.TriangulateAll([above643Polygon]), lines);
        EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([above643Polygon]), lines);
#if !DEBUG
        EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([above643Polygon]), lines);
#endif

        const int above1290Half = 322;
        const int above1290Height = above1290Half * above1290Half + 1;
        var above1290Points = new List<PointF64>();
        for (var x = -above1290Half; x <= above1290Half; x++)
        {
            above1290Points.Add(new(x, above1290Height - x * x));
            if (x == 0) above1290Points.Add(new(0.5, above1290Height - 0.25));
        }
        for (var x = above1290Half; x >= -above1290Half; x--) above1290Points.Add(new(x, x * x - above1290Height));
        var above1290Polygon = Polygon.FromPointsAndIsHole(above1290Points, false);
        above1290Polygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[above-1290-vertex-count] n={above1290Polygon.NumPoints}");
        EmitPolygon("input", above1290Polygon, lines);
        EmitOutcome("ear", EarClipping.TriangulateAll([above1290Polygon]), lines);
        EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([above1290Polygon]), lines);
#if !DEBUG
        EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([above1290Polygon]), lines);
#endif

        const int large1538Half = 384;
        const int large1538Height = large1538Half * large1538Half + 1;
        var large1538Points = new List<PointF64>();
        for (var x = -large1538Half; x <= large1538Half; x++) large1538Points.Add(new(x, large1538Height - x * x));
        for (var x = large1538Half; x >= -large1538Half; x--) large1538Points.Add(new(x, x * x - large1538Height));
        var large1538Polygon = Polygon.FromPointsAndIsHole(large1538Points, false);
        large1538Polygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[large-1538-vertex-count] n={large1538Polygon.NumPoints}");
        EmitPolygon("input", large1538Polygon, lines);
        EmitOutcome("ear", EarClipping.TriangulateAll([large1538Polygon]), lines);
        EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([large1538Polygon]), lines);
#if !DEBUG
        EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([large1538Polygon]), lines);
#endif

        const int large2050Half = 512;
        const int large2050Height = large2050Half * large2050Half + 1;
        var large2050Points = new List<PointF64>();
        for (var x = -large2050Half; x <= large2050Half; x++) large2050Points.Add(new(x, large2050Height - x * x));
        for (var x = large2050Half; x >= -large2050Half; x--) large2050Points.Add(new(x, x * x - large2050Height));
        var large2050Polygon = Polygon.FromPointsAndIsHole(large2050Points, false);
        large2050Polygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[large-2050-vertex-count] n={large2050Polygon.NumPoints}");
        EmitPolygon("input", large2050Polygon, lines);
        EmitOutcome("ear", EarClipping.TriangulateAll([large2050Polygon]), lines);
        EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([large2050Polygon]), lines);
#if !DEBUG
        EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([large2050Polygon]), lines);
#endif

        const int largestHalf = 160;
        const int largestHeight = largestHalf * largestHalf + 1;
        var largestVertexPoints = new List<PointF64>();
        for (var x = -largestHalf; x <= largestHalf; x++) largestVertexPoints.Add(new(x, largestHeight - x * x));
        for (var x = largestHalf; x >= -largestHalf; x--) largestVertexPoints.Add(new(x, x * x - largestHeight));
        var largestVertexPolygon = Polygon.FromPointsAndIsHole(largestVertexPoints, false);
        largestVertexPolygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[largest-vertex-count] n={largestVertexPolygon.NumPoints}");
        EmitPolygon("input", largestVertexPolygon, lines);
        EmitOutcome("ear", EarClipping.TriangulateAll([largestVertexPolygon]), lines);
        EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([largestVertexPolygon]), lines);
        EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([largestVertexPolygon]), lines);

        var aboveAllocationPoints = new List<PointF64>();
        for (var x = -largestHalf; x <= largestHalf; x++)
        {
            aboveAllocationPoints.Add(new(x, largestHeight - x * x));
            if (x == 0) aboveAllocationPoints.Add(new(0.5, largestHeight - 0.25));
        }
        for (var x = largestHalf; x >= -largestHalf; x--) aboveAllocationPoints.Add(new(x, x * x - largestHeight));
        var aboveAllocationPolygon = Polygon.FromPointsAndIsHole(aboveAllocationPoints, false);
        aboveAllocationPolygon.Props.SetOrientation(Orientation.CounterClockwise);
        lines.Add($"[above-allocation-probe] n={aboveAllocationPolygon.NumPoints}");
        EmitPolygon("input", aboveAllocationPolygon, lines);
        EmitOutcome("ear", EarClipping.TriangulateAll([aboveAllocationPolygon]), lines);
        EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([aboveAllocationPolygon]), lines);
        EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([aboveAllocationPolygon]), lines);

        var repeatedCases = new (string Name, PointF64[] Points)[]
        {
            ("closing-repeated", [new(0, 0), new(4, 0), new(4, 4), new(0, 4), new(4, 0)]),
            ("interior-touch", [new(0, 0), new(6, 0), new(6, 6), new(3, 3), new(0, 6), new(3, 3)])
        };
        foreach (var (name, points) in repeatedCases)
        {
            var polygon = Polygon.FromPointsAndIsHole(points, false);
            polygon.Props.SetOrientation(Orientation.CounterClockwise);
            lines.Add($"[repeated-nonadjacent-{name}]");
            EmitPolygon("input", polygon, lines);
            EmitOutcome("ear", EarClipping.TriangulateAll([polygon]), lines);
            EmitOutcome("monotone", MonotonePartitioning.TriangulateAll([polygon]), lines);
            EmitOutcome("optimal", OptimalTriangulation.TriangulateAll([polygon]), lines);
        }

        var actual = string.Join('\n', lines) + "\n";
        var fixtureName =
#if DEBUG
            "random-triangulations.snap";
#else
            "random-triangulations-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Polygon", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Degenerate_and_valid_polygon_outcomes_match_each_pinned_entry_point()
    {
        static string Status(Func<PolygonResult<IReadOnlyList<Polygon>>> operation)
        {
            try
            {
                var result = operation();
                return result.IsOk ? $"ok:{result.Value!.Count}" : $"err:{result.Error}";
            }
            catch (Exception) { return "panic"; }
        }
        static void Emit(string name, PointF64[] points, bool isHole, List<string> lines)
        {
            var polygon = Polygon.FromPointsAndIsHole(points, isHole);
            lines.Add($"[{name}]|ear={Status(() => EarClipping.Triangulate(polygon))}" +
                $"|monotone={Status(() => MonotoneTriangulation.Triangulate(polygon))}" +
                $"|optimal={Status(() => OptimalTriangulation.Triangulate(polygon))}" +
                $"|remove-holes={Status(() => HoleRemoval.RemoveHoles([polygon]))}" +
                $"|ear-all={Status(() => EarClipping.TriangulateAll([polygon]))}" +
                $"|monotone-all={Status(() => MonotonePartitioning.TriangulateAll([polygon]))}" +
                $"|optimal-all={Status(() => OptimalTriangulation.TriangulateAll([polygon]))}");
        }

        static string PolygonBits(IEnumerable<Polygon> polygons) => string.Join('/', polygons.Select(polygon =>
            $"{(polygon.IsHole ? "H" : "S")}:[{string.Join(';', polygon.Props.Points.Select(point => $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16},{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}"))}]"));
        static string Detailed(Func<PolygonResult<IReadOnlyList<Polygon>>> operation)
        {
            try
            {
                var result = operation();
                return result.IsOk ? $"ok:{result.Value!.Count}:{PolygonBits(result.Value)}" : $"err:{result.Error}";
            }
            catch (Exception) { return "panic"; }
        }
        static void EmitPolygonSet(string name, PointF64[] outerPoints, PointF64[][] holePoints, List<string> lines)
        {
            var outer = Polygon.FromPointsAndIsHole(outerPoints, false);
            var input = new[] { outer }.Concat(holePoints.Select(points => Polygon.FromPointsAndIsHole(points, true))).ToArray();
            lines.Add($"[{name}]|remove-holes={Detailed(() => HoleRemoval.RemoveHoles(input))}" +
                $"|ear-all={Detailed(() => EarClipping.TriangulateAll(input))}" +
                $"|monotone-all={Detailed(() => MonotonePartitioning.TriangulateAll(input))}" +
                $"|optimal-all={Detailed(() => OptimalTriangulation.TriangulateAll(input))}");
        }
        static void EmitTouchingHoles(string name, PointF64[][] holePoints, List<string> lines) =>
            EmitPolygonSet(name, [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], holePoints, lines);
        static void EmitTouchingHole(string name, PointF64[] holePoints, List<string> lines) =>
            EmitTouchingHoles(name, [holePoints], lines);

        var lines = new List<string>();
        Emit("empty", [], false, lines);
        Emit("single", [new(1, 1)], false, lines);
        Emit("two", [new(0, 0), new(1, 1)], false, lines);
        Emit("collinear", [new(0, 0), new(1, 0), new(2, 0)], false, lines);
        Emit("duplicates", [new(0, 0), new(0, 0), new(1, 0), new(1, 1)], false, lines);
        Emit("zero-area", [new(5, 5), new(5, 5), new(5, 5)], false, lines);
        Emit("hole-only", [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], true, lines);
        Emit("square", [new(0, 0), new(4, 0), new(4, 3), new(0, 3)], false, lines);
        EmitTouchingHole("hole-shares-edge", [new(0, 3), new(3, 3), new(3, 7), new(0, 7)], lines);
        EmitTouchingHole("hole-touches-vertex", [new(0, 0), new(3, 2), new(3, 5), new(0, 4)], lines);
        EmitTouchingHoles("two-holes-share-opposite-edges", [
            [new(0, 3), new(3, 3), new(3, 7), new(0, 7)],
            [new(7, 3), new(10, 3), new(10, 7), new(7, 7)]], lines);
        EmitPolygonSet("collinear-outer-with-hole", [new(0, 0), new(5, 0), new(10, 0)], [
            [new(2, 1), new(3, 2), new(4, 1)]], lines);
        EmitPolygonSet("bowtie-outer", [new(0, 0), new(10, 10), new(0, 10), new(10, 0)], [], lines);
        EmitPolygonSet("overlapping-holes", [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], [
            [new(2, 2), new(6, 2), new(6, 6), new(2, 6)],
            [new(4, 4), new(8, 4), new(8, 8), new(4, 8)]], lines);
        EmitPolygonSet("coincident-holes", [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], [
            [new(2, 2), new(6, 2), new(6, 6), new(2, 6)],
            [new(2, 2), new(6, 2), new(6, 6), new(2, 6)]], lines);
        EmitPolygonSet("nested-holes", [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], [
            [new(2, 2), new(8, 2), new(8, 8), new(2, 8)],
            [new(4, 4), new(6, 4), new(6, 6), new(4, 6)]], lines);
        EmitPolygonSet("hole-crosses-outer-edge", [new(0, 0), new(10, 0), new(10, 10), new(0, 10)], [
            [new(8, 4), new(12, 4), new(12, 7), new(8, 7)]], lines);
        EmitPolygonSet("pentagram-outer", [new(5, 0), new(2, 10), new(10, 4), new(0, 4), new(8, 10)], [], lines);
        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Polygon", "outcomes.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Polygon_algorithms_handle_the_pinned_degenerate_cases_without_throwing()
    {
        PointF64[][] cases =
        [
            [],
            [new(1,1)],
            [new(0,0),new(1,1)],
            [new(0,0),new(1,0),new(2,0)],
            [new(0,0),new(0,0),new(1,0),new(1,1)],
            [new(5,5),new(5,5),new(5,5)],
        ];

        foreach (var points in cases) ExerciseAll(Polygon.FromPointsAndIsHole(points,false));
    }

    [Fact]
    public void Polygon_algorithms_handle_one_thousand_pinned_random_arbitrary_inputs_without_throwing()
    {
        var rng=new Lcg(0xBADC0DE);
        for(var iteration=0;iteration<1000;iteration++)
        {
            var count=rng.Range(0,16);
            var points=new PointF64[count];
            for(var i=0;i<count;i++)points[i]=new(rng.Range(0,300),rng.Range(0,300));
            ExerciseAll(Polygon.FromPointsAndIsHole(points,rng.NextDouble()<.3));
        }
    }

    private static void ExerciseAll(Polygon polygon)
    {
        _=EarClipping.Triangulate(polygon);
        _=MonotoneTriangulation.Triangulate(polygon);
        _=OptimalTriangulation.Triangulate(polygon);
        _=HoleRemoval.RemoveHoles([polygon]);
        _=EarClipping.TriangulateAll([polygon]);
        _=MonotonePartitioning.TriangulateAll([polygon]);
        _=OptimalTriangulation.TriangulateAll([polygon]);
    }

    private static Polygon RandomSimplePolygon(Lcg rng)
    {
        var count = rng.Range(3, 13);
        var points = new List<PointF64>(count);
        for (var k = 0; k < count; k++)
        {
            var baseAngle = k * Math.Tau / count;
            var jitter = (rng.NextDouble() - .5) * (Math.Tau / count) * .8;
            var angle = baseAngle + jitter;
            var radius = 40 + rng.NextDouble() * 100;
            points.Add(new(160 + radius * Math.Cos(angle), 160 + radius * Math.Sin(angle)));
        }
        var polygon = Polygon.FromPointsAndIsHole(points, false);
        polygon.Props.SetOrientation(Orientation.CounterClockwise);
        return polygon;
    }

    private static BinaryImage RenderTriangles(IReadOnlyList<Polygon> triangles)
    {
        var image = new BinaryImage(Canvas, Canvas);
        foreach (var triangle in triangles)
        {
            var a = triangle.GetPoint(0).RoundToPointI32();
            var b = triangle.GetPoint(1).RoundToPointI32();
            var c = triangle.GetPoint(2).RoundToPointI32();
            Rasterizers.RasterizeTriangle(a, b, c, image);
        }
        return image;
    }

    private static BinaryImage RenderEvenOdd(IReadOnlyList<PointF64> points)
    {
        var image = new BinaryImage(Canvas, Canvas);
        for (var y = 0; y < Canvas; y++)
        for (var x = 0; x < Canvas; x++)
            if (Contains(points, x + .5, y + .5)) image.SetPixel(x, y, true);
        return image;
    }

    private static bool Contains(IReadOnlyList<PointF64> points, double x, double y)
    {
        var inside = false;
        var previous = points.Count - 1;
        for (var current = 0; current < points.Count; current++)
        {
            var a = points[current];
            var b = points[previous];
            if ((a.Y > y) != (b.Y > y) && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
            previous = current;
        }
        return inside;
    }

    private static long Area(BinaryImage image)
    {
        long area = 0;
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++) if (image.GetPixel(x, y)) area++;
        return area;
    }

    private static double IoU(BinaryImage a, BinaryImage b)
    {
        long intersection = 0, union = 0;
        for (var y = 0; y < a.Height; y++)
        for (var x = 0; x < a.Width; x++)
        {
            var pa = a.GetPixel(x, y); var pb = b.GetPixel(x, y);
            if (pa && pb) intersection++;
            if (pa || pb) union++;
        }
        return union == 0 ? 1 : (double)intersection / union;
    }

    private sealed class Lcg(ulong seed)
    {
        private ulong _state = seed ^ 0x9E3779B97F4A7C15;
        public ulong NextUInt64()
        {
            _state = unchecked(_state * 6364136223846793005 + 1442695040888963407);
            return _state;
        }
        public double NextDouble() => (NextUInt64() >> 11) / 9007199254740992.0;
        public int Range(int lower, int upper) => lower + (int)(NextUInt64() % (uint)(upper - lower));
    }
}
