using VisionCortex;
using VisionCortex.PolyPartition;
using Xunit;

namespace VisionCortex.Tests;

public sealed class PolygonPredicateParityTests
{
    [Fact]
    public void Public_predicates_match_complete_pinned_finite_and_ieee_edge_outputs()
    {
        static PointF64 Point(int x, int y) => new(x, y);
        static string Bool(bool value) => value ? "true" : "false";
        static string Encode(double value)
        {
            if (double.IsNaN(value)) return BitConverter.DoubleToInt64Bits(value) < 0 ? "-nan" : "nan";
            if (double.IsPositiveInfinity(value)) return "inf";
            if (double.IsNegativeInfinity(value)) return "-inf";
            return BitConverter.DoubleToUInt64Bits(value).ToString("x16");
        }

        var lines = new List<string>();
        for (var i = 0; i < 256; i++)
        {
            PointF64 P(int n) => Point((n * 37 % 23) - 11, (n * 19 % 29) - 14);
            var a = P(i); var b = P(i + 7); var c = P(i + 13); var q = P(i + 21);
            var normalized = PolygonPredicates.Normalize(a);
            var distance = PolygonPredicates.Distance(a, b);
            var line = string.Join('|', i,
                Bool(PolygonPredicates.F64Approximately(a.X, b.X)),
                Bool(PolygonPredicates.PointF64Approximately(a, b)),
                Bool(PolygonPredicates.IsConvex(a, b, c)),
                Bool(PolygonPredicates.IsReflex(a, b, c)),
                Bool(PolygonPredicates.IsInside(a, b, c, q)),
                Bool(PolygonPredicates.IsInCone(a, b, c, q)),
                Bool(PolygonPredicates.Intersects(a, b, c, q)),
                Encode(normalized.X), Encode(normalized.Y), Encode(distance));
            lines.Add(line);
        }

        var epsilon = BitConverter.UInt64BitsToDouble(0x3e7ad7f29abcaf48);
        var nan = BitConverter.UInt64BitsToDouble(0x7ff8000000000000);
        var negativeNan = BitConverter.UInt64BitsToDouble(0xfff8000000000001);
        var edges = new (double A, double B)[]
        {
            (0.0, epsilon), (0.0, BitConverter.UInt64BitsToDouble(BitConverter.DoubleToUInt64Bits(epsilon) + 1)),
            (-0.0, 0.0), (double.PositiveInfinity, double.PositiveInfinity),
            (double.NegativeInfinity, double.PositiveInfinity), (nan, 0.0), (negativeNan, 0.0),
        };
        for (var i = 0; i < edges.Length; i++)
        {
            var (x, y) = edges[i];
            var p = new PointF64(x, y); var q = new PointF64(y, x);
            var normalized = PolygonPredicates.Normalize(p);
            lines.Add(string.Join('|', $"edge-{i}",
                Bool(PolygonPredicates.F64Approximately(x, y)),
                Bool(PolygonPredicates.PointF64Approximately(p, q)),
                Bool(PolygonPredicates.Intersects(p, q, new(1, 0), new(0, 1))),
                Encode(normalized.X), Encode(normalized.Y),
                Encode(PolygonPredicates.Distance(p, q))));
        }

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Polygon", "predicates.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
