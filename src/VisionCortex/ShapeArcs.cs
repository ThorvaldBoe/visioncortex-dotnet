namespace VisionCortex;

/// <summary>Bezier approximations for circular corners from VisionCortex 0.9.3.</summary>
public static class ShapeArcs
{
    private const double ArcA = 1.00005519 - 1.0;
    private const double ArcB = 1.0 - 0.55342686;
    private const double ArcC = 1.0 - 0.99873585;

    /// <summary>Builds one circular quarter-arc; the diagonal p0-to-p3 constraint follows upstream.</summary>
    public static Spline CircularArc(PointI32 p0, PointI32 corner, PointI32 p3)
    {
        var dx = Math.Sign(corner.X.CompareTo(p0.X));
        var dy = Math.Sign(corner.Y.CompareTo(p0.Y));
        var dxx = Math.Sign(p3.X.CompareTo(corner.X));
        var dyy = Math.Sign(p3.Y.CompareTo(corner.Y));
        var start = new PointF64(p0.X, p0.Y);
        var ap = new PointF64(corner.X, corner.Y);
        var end = new PointF64(p3.X, p3.Y);
        var radius = Math.Abs(end.X - start.X);
        var a = radius * ArcA;
        var b = radius * ArcB;
        var c = radius * ArcC;
        var spline = new Spline();

        if (dx != 0 && dy == 0)
        {
            start = new(start.X, start.Y - dyy * a);
            end = new(end.X + dx * a, end.Y);
            spline = new Spline(start);
            spline.Add(new(ap.X - dx * b, ap.Y + dyy * c),
                new(ap.X - dx * c, ap.Y + dyy * b), end);
        }
        else if (dx == 0 && dy != 0)
        {
            start = new(start.X - dxx * a, start.Y);
            end = new(end.X, end.Y + dy * a);
            spline = new Spline(start);
            spline.Add(new(ap.X + dxx * c, ap.Y - dy * b),
                new(ap.X + dxx * b, ap.Y - dy * c), end);
        }
        else
        {
            throw new ArgumentException($"Unsupported quarter-arc orientation ({dx},{dy}).", nameof(corner));
        }
        return spline;
    }

    public static Spline ApproximateCircle(PointI32 leftTop, int diameter)
    {
        var radius = diameter / 2;
        var a = new PointI32(RustArithmetic.AddI32(leftTop.X, radius), leftTop.Y);
        var b = new PointI32(RustArithmetic.AddI32(leftTop.X, diameter), leftTop.Y);
        var c = new PointI32(b.X, RustArithmetic.AddI32(b.Y, radius));
        var spline = CircularArc(a, b, c);
        b = new(b.X, RustArithmetic.AddI32(b.Y, diameter));
        a = new(a.X, RustArithmetic.AddI32(a.Y, diameter));
        AppendWithoutStart(spline, CircularArc(c, b, a));
        b = new(leftTop.X, b.Y);
        c = new(leftTop.X, c.Y);
        AppendWithoutStart(spline, CircularArc(a, b, c));
        b = leftTop;
        a = new(a.X, leftTop.Y);
        AppendWithoutStart(spline, CircularArc(c, b, a));
        return spline;
    }

    private static void AppendWithoutStart(Spline target, Spline arc) => target.Points.AddRange(arc.Points.Skip(1));
}
