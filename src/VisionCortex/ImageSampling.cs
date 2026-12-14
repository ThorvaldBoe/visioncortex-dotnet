namespace VisionCortex;

/// <summary>Scalar row-major image from VisionCortex's generic ScalarField.</summary>
public class ScalarField<T> where T : new()
{
    private readonly Field<T> _field;
    public int Width => checked((int)_field.WidthUSize);
    public int Height => checked((int)_field.HeightUSize);
    public nuint WidthUSize => _field.WidthUSize;
    public nuint HeightUSize => _field.HeightUSize;

    public ScalarField() : this((nuint)0, (nuint)0) { }

    public ScalarField(int width, int height)
        : this(CheckedDimension(width, nameof(width)), CheckedDimension(height, nameof(height))) { }

    public ScalarField(nuint width, nuint height)
    {
        _field = Field<T>.WithDefault<T>(width, height);
    }

    public static ScalarField<T> NewWH(int width, int height) => new(width, height);
    public static ScalarField<T> NewWH(nuint width, nuint height) => new(width, height);

    public T GetPixel(int x, int y) => GetPixel(CheckedCoordinate(x), CheckedCoordinate(y));
    public T GetPixel(nuint x, nuint y)
    {
        if (!_field.TryPeek(_field.IndexAt(x, y), out var value))
            throw new IndexOutOfRangeException("Pixel coordinates are outside the image.");
        return value;
    }

    public void SetPixel(int x, int y, T value) => SetPixel(CheckedCoordinate(x), CheckedCoordinate(y), value);
    public void SetPixel(nuint x, nuint y, T value) => _field.Replace(_field.IndexAt(x, y), value);

    private static nuint CheckedDimension(int value, string parameterName)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(value, parameterName);
        return (nuint)value;
    }

    private static nuint CheckedCoordinate(int value)
    {
        if (value < 0) throw new IndexOutOfRangeException("Pixel coordinates are outside the image.");
        return (nuint)value;
    }
}

/// <summary>16-bit single-channel image used for run-width maps.</summary>
public sealed class MonoImage : ScalarField<ushort>
{
    public MonoImage() { }
    public MonoImage(int width, int height) : base(width, height) { }
    public MonoImage(nuint width, nuint height) : base(width, height) { }
    public new static MonoImage NewWH(int width, int height) => new(width, height);
    public new static MonoImage NewWH(nuint width, nuint height) => new(width, height);
}

public static class ImageSampling
{
    public static Color? BilinearInterpolateSafe(ColorImage image, PointF32 point)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (float.IsNegative(point.X) || float.IsNegative(point.Y)) return null;
        var maxX = RustArithmetic.SubtractNUInt((nuint)(uint)image.Width, 1);
        if (point.X > (float)maxX) return null;
        var maxY = RustArithmetic.SubtractNUInt((nuint)(uint)image.Height, 1);
        if (point.Y > (float)maxY) return null;
        return BilinearInterpolate(image, point);
    }

    public static Color BilinearInterpolate(ColorImage image, PointF32 point)
    {
        ArgumentNullException.ThrowIfNull(image);
        // Rust's f32-as-usize conversion saturates: negatives and NaN become zero.
        static int ToUsizeIndex(float value)
        {
            if (float.IsNaN(value) || value <= 0) return 0;
            if (value >= int.MaxValue) return int.MaxValue;
            return (int)value;
        }
        var x0 = ToUsizeIndex(MathF.Floor(point.X)); var x1 = ToUsizeIndex(MathF.Ceiling(point.X));
        var y0 = ToUsizeIndex(MathF.Floor(point.Y)); var y1 = ToUsizeIndex(MathF.Ceiling(point.Y));
        var c00 = image.GetPixel(x0, y0); var c01 = image.GetPixel(x0, y1);
        var c10 = image.GetPixel(x1, y0); var c11 = image.GetPixel(x1, y1);
        byte Interpolate(int channel)
        {
            var f00 = c00.Channel(channel)!.Value; var f01 = c01.Channel(channel)!.Value;
            var f10 = c10.Channel(channel)!.Value; var f11 = c11.Channel(channel)!.Value;
            var x = point.X - MathF.Floor(point.X); var y = point.Y - MathF.Floor(point.Y);
            var value = f00 * (1f - x) * (1f - y) + f10 * x * (1f - y) +
                f01 * (1f - x) * y + f11 * x * y;
            if (float.IsNaN(value) || value <= 0) return 0;
            if (value >= byte.MaxValue) return byte.MaxValue;
            return (byte)value;
        }
        return new(Interpolate(0), Interpolate(1), Interpolate(2), Interpolate(3));
    }
}
