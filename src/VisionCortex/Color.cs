namespace VisionCortex;

/// <summary>RGBA color with 8-bit channels. <see cref="New"/> defaults alpha to 255.</summary>
public readonly record struct Color(byte R, byte G, byte B, byte A)
{
    public Color(byte r, byte g, byte b) : this(r, g, b, 255) { }

    /// <summary>The Rust derived default is transparent black (all channels zero).</summary>
    public static Color TransparentBlack => default;
    public static Color Black => new(0, 0, 0);
    public static Color White => new(255, 255, 255);
    public static Color New(byte r, byte g, byte b) => new(r, g, b);
    public static Color NewRgba(byte r, byte g, byte b, byte a) => new(r, g, b, a);

    public uint MeanRgb => ((uint)R + G + B) / 3;
    public ColorI32 ToColorI32() => new(R, G, B);
    public string ToHexString() => $"#{R:x2}{G:x2}{B:x2}";
    public string ToColorString() => $"rgb({R}, {G}, {B})";
}

public readonly record struct ColorI32(int R, int G, int B)
{
    public static ColorI32 New(Color color) => new(color.R, color.G, color.B);
    public ColorI32 Add(ColorI32 other) => new(checked(R + other.R), checked(G + other.G), checked(B + other.B));
    public ColorI32 Diff(ColorI32 other) => new(checked(R - other.R), checked(G - other.G), checked(B - other.B));
    public int DistanceSquared(ColorI32 other)
    {
        var dr = (long)R - other.R; var dg = (long)G - other.G; var db = (long)B - other.B;
        return checked((int)(dr * dr + dg * dg + db * db));
    }
    public int Grayscale => checked((R + G + B) / 3);
    public int Absolute => checked(Math.Abs(R) + Math.Abs(G) + Math.Abs(B));
    public Color ToColor() => new(unchecked((byte)R), unchecked((byte)G), unchecked((byte)B));
}

/// <summary>Unsigned channel totals and sample count used by color clustering.</summary>
public struct ColorSum : IEquatable<ColorSum>
{
    public uint R { get; set; }
    public uint G { get; set; }
    public uint B { get; set; }
    public uint A { get; set; }
    public uint Counter { get; set; }

    public void Add(Color color)
    {
        R = checked(R + color.R); G = checked(G + color.G); B = checked(B + color.B);
        A = checked(A + color.A); Counter = checked(Counter + 1);
    }
    public void Subtract(Color color)
    {
        R = checked(R - color.R); G = checked(G - color.G); B = checked(B - color.B);
        A = checked(A - color.A); Counter = checked(Counter - 1);
    }
    public void Merge(ColorSum other)
    {
        R = checked(R + other.R); G = checked(G + other.G); B = checked(B + other.B);
        A = checked(A + other.A); Counter = checked(Counter + other.Counter);
    }
    public void Unmerge(ColorSum other)
    {
        R = checked(R - other.R); G = checked(G - other.G); B = checked(B - other.B);
        A = checked(A - other.A); Counter = checked(Counter - other.Counter);
    }
    public Color Average() => new(
        unchecked((byte)(R / Counter)), unchecked((byte)(G / Counter)),
        unchecked((byte)(B / Counter)), unchecked((byte)(A / Counter)));
    public void Clear() => this = default;
    public readonly bool Equals(ColorSum other) => R == other.R && G == other.G && B == other.B && A == other.A && Counter == other.Counter;
    public override readonly bool Equals(object? obj) => obj is ColorSum other && Equals(other);
    public override readonly int GetHashCode() => HashCode.Combine(R, G, B, A, Counter);
}
