namespace VisionCortex;

/// <summary>Relative intersection parameters for two line segments.</summary>
public readonly struct Intersection : IEquatable<Intersection>
{
    public double Mua { get; }
    public double Mub { get; }

    public Intersection(double mua, double mub) { Mua = mua; Mub = mub; }

    public bool Outside()
    {
        const double tolerance = 1e-3;
        return Mua < -tolerance || Mua > 1 + tolerance || Mub < -tolerance || Mub > 1 + tolerance;
    }

    public bool Inside() => !Outside();
    public bool Coincide() => double.IsNaN(Mua) && double.IsNaN(Mub);

    public bool Equals(Intersection other)
    {
        if (Coincide() && other.Coincide()) return true;
        return Mua == other.Mua && Mub == other.Mub;
    }

    public override bool Equals(object? obj) => obj is Intersection other && Equals(other);
    public override int GetHashCode() => Coincide() ? 0 : HashCode.Combine(Mua, Mub);
    public static bool operator ==(Intersection left, Intersection right) => left.Equals(right);
    public static bool operator !=(Intersection left, Intersection right) => !left.Equals(right);
}

/// <summary>Path line and segment geometry helpers from VisionCortex.</summary>
public static class PathGeometry
{
    public static (PointF64 Point, Intersection Intersection)? FindIntersection(
        PointF64 p1, PointF64 p2, PointF64 p3, PointF64 p4)
    {
        var denominator = (p4.Y - p3.Y) * (p2.X - p1.X) - (p4.X - p3.X) * (p2.Y - p1.Y);
        var numeratorA = (p4.X - p3.X) * (p1.Y - p3.Y) - (p4.Y - p3.Y) * (p1.X - p3.X);
        var numeratorB = (p2.X - p1.X) * (p1.Y - p3.Y) - (p2.Y - p1.Y) * (p1.X - p3.X);

        if (Negligible(denominator) && Negligible(numeratorA) && Negligible(numeratorB))
            return (Midpoint(p1, p2), new Intersection(double.NaN, double.NaN));
        if (Negligible(denominator)) return null;

        var mua = numeratorA / denominator;
        var mub = numeratorB / denominator;
        return (new PointF64(p1.X + mua * (p2.X - p1.X), p1.Y + mua * (p2.Y - p1.Y)), new(mua, mub));
    }

    private static bool Negligible(double value) => -1e-7 < value && value < 1e-7;
    private static PointF64 Midpoint(PointF64 p1, PointF64 p2) => new((p1.X + p2.X) / 2, (p1.Y + p2.Y) / 2);
}
