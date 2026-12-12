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
}
