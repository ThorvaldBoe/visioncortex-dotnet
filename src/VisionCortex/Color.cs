namespace VisionCortex;

/// <summary>Provides indexed channel access for color values.</summary>
public interface IColorType<TValue> where TValue : struct
{
    TValue? Channel(int index);
    TValue? Channel(nuint index) => index <= int.MaxValue ? Channel((int)index) : null;
}

/// <summary>RGBA color with 8-bit channels. <see cref="New"/> defaults alpha to 255.</summary>
public readonly record struct Color(byte R, byte G, byte B, byte A) : IColorType<byte>
{
    public Color(byte r, byte g, byte b) : this(r, g, b, 255) { }

    /// <summary>The Rust derived default is transparent black (all channels zero).</summary>
    public static Color TransparentBlack => default;
    public static Color Black => new(0, 0, 0);
    public static Color White => new(255, 255, 255);
    public static Color Red => new(255, 0, 0);
    public static Color New(byte r, byte g, byte b) => new(r, g, b);
    public static Color NewRgba(byte r, byte g, byte b, byte a) => new(r, g, b, a);

    public uint MeanRgb => ((uint)R + G + B) / 3;
    public ColorI32 ToColorI32() => new(R, G, B);
    public string ToHexString() => $"#{R:X2}{G:X2}{B:X2}";
    public string ToColorString() => string.Create(
        System.Globalization.CultureInfo.InvariantCulture,
        $"rgba({R},{G},{B},{(double)A / 255.0})");
    public ColorHsv ToHsv()
    {
        var r = (double)R / 255; var g = (double)G / 255; var b = (double)B / 255;
        var max = Math.Max(r, Math.Max(g, b)); var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        var saturation = max == 0 ? 0 : delta / max;
        double hue;
        if (max == min) hue = 0;
        else if (max == r) hue = (g - b) / delta + (g < b ? 6 : 0);
        else if (max == g) hue = (b - r) / delta + 2;
        else hue = (r - g) / delta + 4;
        if (max != min) hue /= 6;
        return new(hue, saturation, max);
    }
    public static Color Average4(Color w, Color x, Color y, Color z) => new(
        (byte)(((uint)w.R + x.R + y.R + z.R) / 4),
        (byte)(((uint)w.G + x.G + y.G + z.G) / 4),
        (byte)(((uint)w.B + x.B + y.B + z.B) / 4),
        (byte)(((uint)w.A + x.A + y.A + z.A) / 4));
    public byte[] RgbBytes => [R, G, B];
    public byte? Channel(int index) => index switch { 0 => R, 1 => G, 2 => B, 3 => A, _ => null };
    public byte? Channel(nuint index) => index switch { 0 => R, 1 => G, 2 => B, 3 => A, _ => null };
    public static Color FromName(ColorName name) => name switch
    {
        ColorName.Black => Black,
        ColorName.White => White,
        ColorName.Red => new(255, 0, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };
    public static Color PaletteColor(int index) => (index % 8) switch
    {
        0 => new(216, 51, 74), 1 => new(255, 232, 96), 2 => new(160, 212, 104), 3 => new(72, 207, 173),
        4 => new(79, 193, 233), 5 => new(93, 156, 236), 6 => new(128, 103, 183), 7 => new(172, 146, 236),
        _ => throw new InvalidOperationException(),
    };
    public static Color PaletteColor(nuint index) => PaletteColor((int)(index % 8));
}

public enum ColorName { Black, White, Red }

public readonly record struct ColorI32(int R, int G, int B)
{
    public static ColorI32 New(Color color) => new(color.R, color.G, color.B);
    public ColorI32 Add(ColorI32 other) => new(AddI32(R, other.R), AddI32(G, other.G), AddI32(B, other.B));
    public ColorI32 Diff(ColorI32 other) => new(SubtractI32(R, other.R), SubtractI32(G, other.G), SubtractI32(B, other.B));
    public int DistanceSquared(ColorI32 other)
    {
        var difference = Diff(other);
        return AddI32(AddI32(MultiplyI32(difference.R, difference.R), MultiplyI32(difference.G, difference.G)), MultiplyI32(difference.B, difference.B));
    }
    public int Grayscale => (int)(((long)R + G + B) / 3);
    public int Absolute => Math.Max(AbsoluteI32(R), Math.Max(AbsoluteI32(G), AbsoluteI32(B)));
    public Color ToColor()
    {
        if ((uint)R >= 256 || (uint)G >= 256 || (uint)B >= 256) throw new ArgumentOutOfRangeException(nameof(ColorI32));
        return new((byte)R, (byte)G, (byte)B);
    }

    private static int AddI32(int left, int right)
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }
    private static int SubtractI32(int left, int right)
    {
#if DEBUG
        return checked(left - right);
#else
        return unchecked(left - right);
#endif
    }
    private static int MultiplyI32(int left, int right)
    {
#if DEBUG
        return checked(left * right);
#else
        return unchecked(left * right);
#endif
    }
    private static int AbsoluteI32(int value)
    {
#if DEBUG
        return checked(Math.Abs(value));
#else
        return value == int.MinValue ? int.MinValue : Math.Abs(value);
#endif
    }
}

public readonly record struct ColorF64(double R, double G, double B)
{
    public bool Equals(ColorF64 other) => R == other.R && G == other.G && B == other.B;
    public override int GetHashCode() => HashCode.Combine(R, G, B);
    public static ColorF64 New(ColorI32 color) => new(color.R, color.G, color.B);
    public double Magnitude => Math.Sqrt(R * R + G * G + B * B);
}

public readonly record struct ColorHsv(double H, double S, double V)
{
    public bool Equals(ColorHsv other) => H == other.H && S == other.S && V == other.V;
    public override int GetHashCode() => HashCode.Combine(H, S, V);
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
        R = AddU32(R, color.R); G = AddU32(G, color.G); B = AddU32(B, color.B);
        A = AddU32(A, color.A); Counter = AddU32(Counter, 1);
    }
    public void Subtract(Color color)
    {
        R = SubtractU32(R, color.R); G = SubtractU32(G, color.G); B = SubtractU32(B, color.B);
        A = SubtractU32(A, color.A); Counter = SubtractU32(Counter, 1);
    }
    public void Merge(ColorSum other)
    {
        R = AddU32(R, other.R); G = AddU32(G, other.G); B = AddU32(B, other.B);
        A = AddU32(A, other.A); Counter = AddU32(Counter, other.Counter);
    }
    public void Unmerge(ColorSum other)
    {
        R = SubtractU32(R, other.R); G = SubtractU32(G, other.G); B = SubtractU32(B, other.B);
        A = SubtractU32(A, other.A); Counter = SubtractU32(Counter, other.Counter);
    }
    public Color Average() => new(
        unchecked((byte)(R / Counter)), unchecked((byte)(G / Counter)),
        unchecked((byte)(B / Counter)), unchecked((byte)(A / Counter)));
    public void Clear() => this = default;
    public readonly bool Equals(ColorSum other) => R == other.R && G == other.G && B == other.B && A == other.A && Counter == other.Counter;
    public override readonly bool Equals(object? obj) => obj is ColorSum other && Equals(other);
    public override readonly int GetHashCode() => HashCode.Combine(R, G, B, A, Counter);

    private static uint AddU32(uint left, uint right)
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }
    private static uint SubtractU32(uint left, uint right)
    {
#if DEBUG
        return checked(left - right);
#else
        return unchecked(left - right);
#endif
    }
}
