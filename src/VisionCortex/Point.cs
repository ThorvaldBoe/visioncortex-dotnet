namespace VisionCortex;

/// <summary>Integer point corresponding to VisionCortex <c>PointI32</c>.</summary>
public readonly record struct PointI32(int X, int Y)
{
    public static PointI32 New(int x, int y) => new(x, y);
    public int Dot(PointI32 other) => unchecked(X * other.X + Y * other.Y);
    public int LengthSquared => Dot(this);
    public PointI32 Translate(PointI32 vector) => this + vector;
    public PointI32 Rotate90(PointI32 origin, bool clockwise) => clockwise
        ? new(unchecked(-(Y - origin.Y) + origin.X), unchecked((X - origin.X) + origin.Y))
        : new(unchecked((Y - origin.Y) + origin.X), unchecked(-(X - origin.X) + origin.Y));
    public bool IsZero => X == 0 && Y == 0;
    public PointF64 ToPointF64() => new(X, Y);
    public PointI32 ToPointI32() => this;
    public PointUSize ToPointUSize() => new(unchecked((nuint)X), unchecked((nuint)Y));
    public string ToSvgString() => $"{X},{Y}";
    public static PointI32 operator +(PointI32 a, PointI32 b) => new(unchecked(a.X + b.X), unchecked(a.Y + b.Y));
    public static PointI32 operator -(PointI32 a, PointI32 b) => new(unchecked(a.X - b.X), unchecked(a.Y - b.Y));
    public static PointI32 operator -(PointI32 p) => new(unchecked(-p.X), unchecked(-p.Y));
}

/// <summary>Double precision point corresponding to VisionCortex <c>PointF64</c>.</summary>
public readonly record struct PointF64(double X, double Y)
{
    public static PointF64 New(double x, double y) => new(x, y);
    public static PointF64 operator +(PointF64 a, PointF64 b) => new(a.X+b.X,a.Y+b.Y);
    public static PointF64 operator -(PointF64 a, PointF64 b) => new(a.X-b.X,a.Y-b.Y);
    public static PointF64 operator -(PointF64 p) => new(-p.X,-p.Y);
    public static PointF64 operator *(PointF64 p,double scale) => new(p.X*scale,p.Y*scale);
    public static PointF64 operator *(double scale,PointF64 p) => p*scale;
    public static PointF64 operator /(PointF64 p,double scale) => new(p.X/scale,p.Y/scale);
    public double Dot(PointF64 other) => X*other.X+Y*other.Y;
    public double Length => Math.Sqrt(Dot(this));
    public PointF64 Translate(PointF64 vector) => this + vector;
    public double Norm => Length;
    public double LengthSquared => Dot(this);
    public double DistanceTo(PointF64 other) => (this - other).Length;
    public PointF64 GetNormalized() => Length == 0 ? default : this / Length;
    public PointF64 Normalized() => GetNormalized();
    public bool IsZero => X == 0 && Y == 0;
    public PointI32 ToPointI32() => new(ToInt32(X), ToInt32(Y));
    public PointI32 RoundToPointI32() => new(ToInt32(Math.Round(X, MidpointRounding.AwayFromZero)), ToInt32(Math.Round(Y, MidpointRounding.AwayFromZero)));
    public PointF32 ToPointF32() => new((float)X, (float)Y);
    public PolarF64 ToPolarF64() => PolarF64.FromPoint(this);
    public string ToSvgString(int? precision = null) => $"{Format(X, precision)},{Format(Y, precision)}";
    public PointF64 Rotate(PointF64 origin, double angle)
    {
        var c = Math.Cos(angle); var s = Math.Sin(angle);
        var x = X - origin.X; var y = Y - origin.Y;
        return new(c * x - s * y + origin.X, s * x + c * y + origin.Y);
    }
    public PointF64 RotateAboutOrigin(double angle) => Rotate(default, angle);
    public static PointF64 FromBiggestComponents(PointF64 a, PointF64 b) => new(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y));
    public static PointF64 FromSmallestComponents(PointF64 a, PointF64 b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y));
    private static int ToInt32(double value) => double.IsNaN(value) ? 0 : value <= int.MinValue ? int.MinValue : value >= int.MaxValue ? int.MaxValue : (int)value;
    private static string Format(double value, int? precision)
    {
        if (precision is null) return value.ToString("G", System.Globalization.CultureInfo.InvariantCulture);
        if (precision < 0) throw new ArgumentOutOfRangeException(nameof(precision));
        var formatted = value.ToString("F" + precision.Value, System.Globalization.CultureInfo.InvariantCulture);
        if (precision == 0 || !formatted.Contains('.', StringComparison.Ordinal)) return formatted;
        return formatted.TrimEnd('0').TrimEnd('.');
    }
}

/// <summary>Single precision point used by color image interpolation.</summary>
public readonly record struct PointF32(float X, float Y)
{
    public PointF64 ToPointF64() => new(X, Y);
    public string ToSvgString(int? precision = null) => $"{Format(X, precision)},{Format(Y, precision)}";

    private static string Format(float value, int? precision)
    {
        if (precision is null) return value.ToString("G", System.Globalization.CultureInfo.InvariantCulture);
        if (precision < 0) throw new ArgumentOutOfRangeException(nameof(precision));
        var formatted = value.ToString("F" + precision.Value, System.Globalization.CultureInfo.InvariantCulture);
        if (precision == 0 || !formatted.Contains('.', StringComparison.Ordinal)) return formatted;
        return formatted.TrimEnd('0').TrimEnd('.');
    }
}

public readonly record struct PointU8(byte X, byte Y)
{
    public string ToSvgString() => $"{X},{Y}";
}

public readonly record struct PointUSize(nuint X, nuint Y)
{
    public string ToSvgString() => $"{X},{Y}";
}
