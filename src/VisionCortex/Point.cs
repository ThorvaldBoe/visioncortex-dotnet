namespace VisionCortex;

/// <summary>Point conversions supported by VisionCortex's public point-type contract.</summary>
public interface IPointType
{
    PointF64 ToPointF64();
    PointI32 ToPointI32();
}

/// <summary>A point value that can be constructed from another VisionCortex point type.</summary>
public interface IPointType<TSelf> : IPointType where TSelf : struct, IPointType<TSelf>
{
    static abstract TSelf From(IPointType point);
}

public static class PointTypeExtensions
{
    public static TSelf To<TSelf>(this IPointType point) where TSelf : struct, IPointType<TSelf> => TSelf.From(point);
}

/// <summary>Formats scalar coordinates with the integer and floating-point rules used in path SVG output.</summary>
public static class NumberFormat
{
    public static string Format(int value, int? precision = null) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static string Format(double value, int? precision = null)
    {
        if (precision is null) return value.ToString("G", System.Globalization.CultureInfo.InvariantCulture);
        if (precision < 0) throw new ArgumentOutOfRangeException(nameof(precision));
        var formatted = value.ToString("F" + precision.Value, System.Globalization.CultureInfo.InvariantCulture);
        if (precision == 0 || !formatted.Contains('.', StringComparison.Ordinal)) return formatted;
        return formatted.TrimEnd('0').TrimEnd('.');
    }
}

/// <summary>Point values that can format themselves as SVG coordinate pairs.</summary>
public interface IToSvgString
{
    string ToSvgString(int? precision = null);
}

/// <summary>Integer point corresponding to VisionCortex <c>PointI32</c>.</summary>
public readonly record struct PointI32(int X, int Y) : IPointType<PointI32>, IToSvgString
{
    public static PointI32 From(IPointType point) => point.ToPointI32();
    public static PointI32 New(int x, int y) => new(x, y);
    public int Dot(PointI32 other) => RustArithmetic.AddI32(RustArithmetic.MultiplyI32(X, other.X), RustArithmetic.MultiplyI32(Y, other.Y));
    public int LengthSquared => Dot(this);
    public PointI32 Translate(PointI32 vector) => this + vector;
    public PointI32 Rotate90(PointI32 origin, bool clockwise) => clockwise
        ? new(RustArithmetic.AddI32(RustArithmetic.NegateI32(RustArithmetic.SubtractI32(Y, origin.Y)), origin.X), RustArithmetic.AddI32(RustArithmetic.SubtractI32(X, origin.X), origin.Y))
        : new(RustArithmetic.AddI32(RustArithmetic.SubtractI32(Y, origin.Y), origin.X), RustArithmetic.AddI32(RustArithmetic.NegateI32(RustArithmetic.SubtractI32(X, origin.X)), origin.Y));
    public bool IsZero => X == 0 && Y == 0;
    public PointF64 ToPointF64() => new(X, Y);
    public PointI32 ToPointI32() => this;
    public PointUSize ToPointUSize() => new(unchecked((nuint)X), unchecked((nuint)Y));
    public string ToSvgString(int? precision = null) => $"{NumberFormat.Format(X, precision)},{NumberFormat.Format(Y, precision)}";
    public static PointI32 operator +(PointI32 a, PointI32 b) => new(RustArithmetic.AddI32(a.X, b.X), RustArithmetic.AddI32(a.Y, b.Y));
    public static PointI32 operator -(PointI32 a, PointI32 b) => new(RustArithmetic.SubtractI32(a.X, b.X), RustArithmetic.SubtractI32(a.Y, b.Y));
    public static PointI32 operator -(PointI32 p) => new(RustArithmetic.NegateI32(p.X), RustArithmetic.NegateI32(p.Y));
    public static PointI32 operator *(PointI32 p, int scale) => new(RustArithmetic.MultiplyI32(p.X, scale), RustArithmetic.MultiplyI32(p.Y, scale));
    public static PointI32 operator /(PointI32 p, int scale) => new(p.X / scale, p.Y / scale);
}

/// <summary>Double precision point corresponding to VisionCortex <c>PointF64</c>.</summary>
public readonly record struct PointF64(double X, double Y) : IPointType<PointF64>, IToSvgString
{
    // Rust's derived PartialEq uses IEEE `==` for each f64 component, where
    // NaN is unequal to itself. Record structs use Double.Equals by default,
    // which treats NaN values as equal, so keep the source value contract here.
    public bool Equals(PointF64 other) => X == other.X && Y == other.Y;
    public override int GetHashCode() => HashCode.Combine(X, Y);
    public static PointF64 From(IPointType point) => point.ToPointF64();
    public PointF64 ToPointF64() => this;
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
    public string ToSvgString(int? precision = null) => $"{NumberFormat.Format(X, precision)},{NumberFormat.Format(Y, precision)}";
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
}

/// <summary>Single precision point used by color image interpolation.</summary>
public readonly record struct PointF32(float X, float Y)
{
    public bool Equals(PointF32 other) => X == other.X && Y == other.Y;
    public override int GetHashCode() => HashCode.Combine(X, Y);
    public static PointF32 operator +(PointF32 a, PointF32 b) => new(a.X + b.X, a.Y + b.Y);
    public static PointF32 operator -(PointF32 a, PointF32 b) => new(a.X - b.X, a.Y - b.Y);
    public static PointF32 operator -(PointF32 p) => new(-p.X, -p.Y);
    public static PointF32 operator *(PointF32 p, float scale) => new(p.X * scale, p.Y * scale);
    public static PointF32 operator *(float scale, PointF32 p) => p * scale;
    public static PointF32 operator /(PointF32 p, float scale) => new(p.X / scale, p.Y / scale);
    public float Dot(PointF32 other) => X * other.X + Y * other.Y;
    public float LengthSquared => Dot(this);
    public float Norm => MathF.Sqrt(LengthSquared);
    public float DistanceTo(PointF32 other) => (this - other).Norm;
    public PointF32 Translate(PointF32 vector) => this + vector;
    public PointF32 Rotate(PointF32 origin, float angle)
    {
        var c = MathF.Cos(angle); var s = MathF.Sin(angle);
        var x = X - origin.X; var y = Y - origin.Y;
        return new(c * x - s * y + origin.X, s * x + c * y + origin.Y);
    }
    public PointF32 RotateAboutOrigin(float angle) => Rotate(default, angle);
    public PointF32 GetNormalized() => Norm == 0 ? default : this / Norm;
    public PointF32 Normalized() => GetNormalized();
    public bool IsZero => X == 0 && Y == 0;
    public PolarF32 ToPolar() => new(MathF.Atan2(Y, X), Norm);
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
    public byte Dot(PointU8 other) => RustArithmetic.AddU8(RustArithmetic.MultiplyU8(X, other.X), RustArithmetic.MultiplyU8(Y, other.Y));
    public byte LengthSquared => Dot(this);
    public PointU8 Translate(PointU8 vector) => this + vector;
    public bool IsZero => X == 0 && Y == 0;
    public static PointU8 operator +(PointU8 a, PointU8 b) => new(RustArithmetic.AddU8(a.X, b.X), RustArithmetic.AddU8(a.Y, b.Y));
    public static PointU8 operator -(PointU8 a, PointU8 b) => new(RustArithmetic.SubtractU8(a.X, b.X), RustArithmetic.SubtractU8(a.Y, b.Y));
    public static PointU8 operator *(PointU8 p, byte scale) => new(RustArithmetic.MultiplyU8(p.X, scale), RustArithmetic.MultiplyU8(p.Y, scale));
    public static PointU8 operator /(PointU8 p, byte scale) => new((byte)(p.X / scale), (byte)(p.Y / scale));
    public string ToSvgString() => $"{X},{Y}";
}

public readonly record struct PointUSize(nuint X, nuint Y)
{
    public nuint Dot(PointUSize other) => RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt(X, other.X), RustArithmetic.MultiplyNUInt(Y, other.Y));
    public nuint LengthSquared => Dot(this);
    public PointUSize Translate(PointUSize vector) => this + vector;
    public bool IsZero => X == 0 && Y == 0;
    public static PointUSize operator +(PointUSize a, PointUSize b) => new(RustArithmetic.AddNUInt(a.X, b.X), RustArithmetic.AddNUInt(a.Y, b.Y));
    public static PointUSize operator -(PointUSize a, PointUSize b) => new(RustArithmetic.SubtractNUInt(a.X, b.X), RustArithmetic.SubtractNUInt(a.Y, b.Y));
    public static PointUSize operator *(PointUSize p, nuint scale) => new(RustArithmetic.MultiplyNUInt(p.X, scale), RustArithmetic.MultiplyNUInt(p.Y, scale));
    public static PointUSize operator /(PointUSize p, nuint scale) => new(p.X / scale, p.Y / scale);
    public string ToSvgString() => $"{X},{Y}";
}
