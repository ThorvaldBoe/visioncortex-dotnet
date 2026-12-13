using VisionCortex;

namespace VisionCortex.PolyPartition;

/// <summary>Geometric predicates shared by VisionCortex polygon partition algorithms.</summary>
public static class PolygonPredicates
{
    public static bool Approximately(double a, double b) => Math.Abs(a - b) <= 1e-7;
    public static bool PointApproximately(PointF64 a, PointF64 b) => Approximately(a.X, b.X) && Approximately(a.Y, b.Y);
    public static bool F64Approximately(double a, double b) => Approximately(a, b);
    public static bool PointF64Approximately(PointF64 a, PointF64 b) => PointApproximately(a, b);
    public static bool IsConvex(PointF64 p1, PointF64 p2, PointF64 p3)
    {
        var value = (p3.Y - p1.Y) * (p2.X - p1.X) - (p3.X - p1.X) * (p2.Y - p1.Y);
        return !double.IsNegative(value);
    }
    public static bool IsReflex(PointF64 p1, PointF64 p2, PointF64 p3)
    {
        var value = (p3.Y - p1.Y) * (p2.X - p1.X) - (p3.X - p1.X) * (p2.Y - p1.Y);
        return double.IsNegative(value);
    }
    public static bool IsInside(PointF64 p1, PointF64 p2, PointF64 p3, PointF64 point) =>
        !(IsConvex(p1, point, p2) || IsConvex(p2, point, p3) || IsConvex(p3, point, p1));
    public static bool IsInCone(PointF64 p1, PointF64 p2, PointF64 p3, PointF64 point)
    {
        if (IsConvex(p1, p2, p3)) return IsConvex(p1, p2, point) && IsConvex(p2, p3, point);
        return IsConvex(p1, p2, point) || IsConvex(p2, p3, point);
    }
    public static PointF64 Normalize(PointF64 point) => point.Length is var length && length != 0 ? point / length : default;
    public static double Distance(PointF64 a, PointF64 b) => (a - b).Length;
    public static bool Intersects(PointF64 a, PointF64 b, PointF64 c, PointF64 d)
    {
        // Rust's f64::NAN constant is positive, while .NET's double.NaN
        // constant is the negative canonical quiet NaN. Map only that exact
        // runtime constant representation; preserve payload/sign variants.
        static double RustNaN(double value) =>
            BitConverter.DoubleToInt64Bits(value) == unchecked((long)0xfff8000000000000)
                ? BitConverter.Int64BitsToDouble(0x7ff8000000000000)
                : value;
        a = new(RustNaN(a.X), RustNaN(a.Y));
        b = new(RustNaN(b.X), RustNaN(b.Y));
        c = new(RustNaN(c.X), RustNaN(c.Y));
        d = new(RustNaN(d.X), RustNaN(d.Y));
        if (a == c || a == d || b == c || b == d) return false;
        var v1 = new PointF64(b.Y - a.Y, a.X - b.X);
        var v2 = new PointF64(d.Y - c.Y, c.X - d.X);
        var dot21 = (c - a).Dot(v1); var dot22 = (d - a).Dot(v1);
        var dot11 = (a - c).Dot(v2); var dot12 = (b - c).Dot(v2);
        return !(!double.IsNegative(dot11 * dot12) || !double.IsNegative(dot21 * dot22));
    }
}
