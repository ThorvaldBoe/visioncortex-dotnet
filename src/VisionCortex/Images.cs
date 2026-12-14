using System.Text;

namespace VisionCortex;

/// <summary>One bit of state per pixel; C# stores bools separately while preserving upstream indexing.</summary>
public sealed partial class BinaryImage
{
    private readonly bool[] _pixels;
    private readonly nuint _width;
    private readonly nuint _height;
    public int Width => checked((int)_width);
    public int Height => checked((int)_height);
    public nuint WidthUSize => _width;
    public nuint HeightUSize => _height;
    public IReadOnlyList<bool> Pixels => _pixels;

    public BinaryImage() : this(0, 0) { }

    public BinaryImage(int width, int height)
    {
        ValidateDimensions(width, height);
        _width = (nuint)width; _height = (nuint)height; _pixels = new bool[checked(width * height)];
    }

    public BinaryImage(nuint width,nuint height)
    {
        var area=RustArithmetic.MultiplyNUInt(width,height);
        _width=width;_height=height;_pixels=new bool[checked((int)area)];
    }

    private BinaryImage(int width, int height, bool[] pixels, bool allowPaddedBits)
    {
        ValidateDimensions(width, height);
        if (pixels.Length < checked(width * height) || !allowPaddedBits && pixels.Length != checked(width * height))
            throw new ArgumentException("Pixel buffer does not match image dimensions.", nameof(pixels));
        _width = (nuint)width; _height = (nuint)height; _pixels = pixels;
    }

    private BinaryImage(nuint width, nuint height, bool[] pixels, bool allowPaddedBits)
    {
        var area = RustArithmetic.MultiplyNUInt(width, height);
        if ((nuint)pixels.Length < area || !allowPaddedBits && (nuint)pixels.Length != area)
            throw new ArgumentException("Pixel buffer does not match image dimensions.", nameof(pixels));
        _width = width; _height = height; _pixels = pixels;
    }

    public static BinaryImage NewWH(int width, int height) => new(width, height);
    public static BinaryImage NewWH(nuint width,nuint height) => new(width,height);
    public BinaryImage Clone()
    {
        return new BinaryImage(_width, _height, (bool[])_pixels.Clone(), allowPaddedBits: true);
    }
    public bool GetPixel(int x, int y) => _pixels[Index(x, y)];
    public bool GetPixel(nuint x,nuint y) => _pixels[NativeIndex(x,y)];
    public bool GetPixelAt(PointI32 point) => GetPixel(point.X, point.Y);
    public bool GetPixelSafe(int x, int y) => InBounds(x, y) && _pixels[y * Width + x];
    public bool GetPixelAtSafe(PointI32 point) => GetPixelSafe(point.X, point.Y);
    public void SetPixel(int x, int y, bool value) => _pixels[Index(x, y)] = value;
    public void SetPixel(nuint x,nuint y,bool value) => _pixels[NativeIndex(x,y)] = value;
    public void SetPixelAt(PointI32 point, bool value) => SetPixel(point.X, point.Y, value);
    public void SetPixelIndex(int index, bool value) => _pixels[index] = value;
    public void SetPixelIndex(nuint index,bool value)
    {
        if (index >= (nuint)_pixels.Length) throw new IndexOutOfRangeException("Pixel index is outside the image buffer.");
        _pixels[(int)index] = value;
    }
    public bool SetPixelSafe(int x, int y, bool value)
    {
        if (!InBounds(x, y)) return false;
        _pixels[y * Width + x] = value;
        return true;
    }
    public void SetPixelAtSafe(PointI32 point, bool value) => SetPixelSafe(point.X, point.Y, value);
    public ulong Area => (ulong)_pixels.LongCount(static p => p);

    /// <summary>Nearest-neighbor inverse-map rotation, with dimensions rounded like Rust f64::round.</summary>
    public BinaryImage Rotate(double angle)
    {
        static nuint RoundedDimension(double value)
        {
            if (double.IsNaN(value) || value <= 0) return 0;
            var rounded = Math.Round(value, MidpointRounding.AwayFromZero);
            if (rounded >= (double)nuint.MaxValue) return nuint.MaxValue;
            return (nuint)rounded;
        }

        var c = Math.Abs(Math.Cos(angle)); var s = Math.Abs(Math.Sin(angle));
        var rotatedWidth = RoundedDimension((double)_width * c + (double)_height * s);
        var rotatedHeight = RoundedDimension((double)_width * s + (double)_height * c);
        var rotated = new BinaryImage(rotatedWidth, rotatedHeight);
        var origin = new PointF64((double)rotatedWidth / 2.0, (double)rotatedHeight / 2.0);
        var offset = new PointF64(
            RustArithmetic.SubtractI32(unchecked((int)rotatedWidth), unchecked((int)_width)) / 2.0,
            RustArithmetic.SubtractI32(unchecked((int)rotatedHeight), unchecked((int)_height)) / 2.0);
        for (nuint y = 0; y < rotatedHeight; y++)
        for (nuint x = 0; x < rotatedWidth; x++)
        {
            var point = new PointF64((double)x, (double)y).Rotate(origin, -angle) - offset;
            var sourceX = (int)Math.Round(point.X, MidpointRounding.AwayFromZero);
            var sourceY = (int)Math.Round(point.Y, MidpointRounding.AwayFromZero);
            rotated.SetPixel(x, y, GetPixelSafe(sourceX, sourceY));
        }
        return rotated;
    }

    public void PasteFrom(BinaryImage source, PointI32 offset)
    {
        ArgumentNullException.ThrowIfNull(source);
        var offsetX = unchecked((nuint)(nint)offset.X);
        var offsetY = unchecked((nuint)(nint)offset.Y);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            if (source.GetPixel(x, y))
            {
                var destinationX = RustArithmetic.AddNUInt((nuint)x, offsetX);
                var destinationY = RustArithmetic.AddNUInt((nuint)y, offsetY);
                if (destinationX >= (nuint)Width || destinationY >= (nuint)Height)
                    throw new IndexOutOfRangeException("Pixel coordinates are outside the image.");
                SetPixel((int)destinationX, (int)destinationY, true);
            }
    }

    public static BinaryImage FromString(string text)
    {
        var lines = text.Split('\n').Select(static line => line.EndsWith('\r') ? line[..^1] : line).ToArray();
        if (text.EndsWith('\n')) lines = lines[..^1];
        var width = lines.Length == 0 ? 0 : lines[0].Length;
        var image = new BinaryImage(width, lines.Length);
        for (var y = 0; y < lines.Length; y++)
            for (var x = 0; x < lines[y].Length; x++)
                image.SetPixel(x, y, lines[y][x] == '*');
        return image;
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++) sb.Append(GetPixel(x, y) ? '*' : '-');
            sb.Append('\n');
        }
        return sb.ToString();
    }

    private int Index(int x, int y)
    {
        if (x < 0 || y < 0) throw new IndexOutOfRangeException("Pixel coordinates cannot be negative.");
        var index = (long)y * Width + x;
        if (index >= _pixels.Length) throw new IndexOutOfRangeException("Pixel index is outside the image buffer.");
        return (int)index;
    }
    private int NativeIndex(nuint x,nuint y)
    {
        var index=RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt(y,_width),x);
        if(index>=(nuint)_pixels.Length)throw new IndexOutOfRangeException("Pixel index is outside the image buffer.");
        return (int)index;
    }
    private bool InBounds(int x, int y) => x >= 0 && y >= 0 && (nuint)x < _width && (nuint)y < _height;
    internal bool[] CopyPixels() => (bool[])_pixels.Clone();

    private static byte[] ToBitBytes(bool[] pixels)
    {
        var bytes = new byte[(pixels.Length + 7) / 8];
        for (var i = 0; i < pixels.Length; i++)
            if (pixels[i]) bytes[i >> 3] |= (byte)(1 << (7 - (i & 7)));
        return bytes;
    }

    private static BinaryImage FromBitBytes(int width, int height, byte[] bytes)
    {
        var pixels = new bool[checked(bytes.Length * 8)];
        for (var i = 0; i < pixels.Length; i++) pixels[i] = (bytes[i >> 3] & (1 << (7 - (i & 7)))) != 0;
        return new BinaryImage(width, height, pixels, allowPaddedBits: true);
    }

    private static BinaryImage FromBitBytes(nuint width, nuint height, byte[] bytes)
    {
        var pixels = new bool[checked(bytes.Length * 8)];
        for (var i = 0; i < pixels.Length; i++) pixels[i] = (bytes[i >> 3] & (1 << (7 - (i & 7)))) != 0;
        return new BinaryImage(width, height, pixels, allowPaddedBits: true);
    }

    private static void ValidateDimensions(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        _ = checked(width * height);
    }
}

/// <summary>Row-major RGBA byte image corresponding to VisionCortex ColorImage.</summary>
public sealed class ColorImage
{
    private readonly byte[] _pixels;
    private readonly nuint _width;
    private readonly nuint _height;
    public int Width => checked((int)_width);
    public int Height => checked((int)_height);
    public nuint WidthUSize => _width;
    public nuint HeightUSize => _height;
    public IReadOnlyList<byte> Pixels => _pixels;

    public ColorImage() : this(0, 0) { }

    public ColorImage(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        _width = (nuint)width; _height = (nuint)height; _pixels = new byte[checked(width * height * 4)];
    }
    public ColorImage(nuint width,nuint height)
    {
        var area=RustArithmetic.MultiplyNUInt(width,height);
        var byteCount=RustArithmetic.MultiplyNUInt(area,4);
        _width=width;_height=height;_pixels=new byte[checked((int)byteCount)];
    }
    public static ColorImage NewWH(int width, int height) => new(width, height);
    public static ColorImage NewWH(nuint width,nuint height) => new(width,height);
    public static ColorImage FromRgbaBytes(int width, int height, byte[] pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        if (pixels.Length != checked(width * height * 4)) throw new ArgumentException("RGBA byte count does not match image dimensions.", nameof(pixels));
        var image = new ColorImage(width, height);
        Array.Copy(pixels, image._pixels, pixels.Length);
        return image;
    }
    public static ColorImage FromRgbaBytes(nuint width,nuint height,byte[] pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        var byteCount=RustArithmetic.MultiplyNUInt(RustArithmetic.MultiplyNUInt(width,height),4);
        if(byteCount!=(nuint)pixels.Length)throw new ArgumentException("RGBA byte count does not match image dimensions.",nameof(pixels));
        var image=new ColorImage(width,height);
        Array.Copy(pixels,image._pixels,pixels.Length);
        return image;
    }
    public Color GetPixel(int x, int y) => GetPixelAt(checked(y * Width + x));
    public Color GetPixel(nuint x,nuint y) => GetPixelAt(RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt(y,_width),x));
    public Color GetPixelAt(nuint index)
    {
        var i=NativeByteOffset(index);
        return new(_pixels[i],_pixels[i+1],_pixels[i+2],_pixels[i+3]);
    }
    public Color GetPixelAt(int index)
    {
        var i = checked(index * 4);
        return new(_pixels[i], _pixels[i + 1], _pixels[i + 2], _pixels[i + 3]);
    }
    public Color? GetPixelSafe(int x, int y) => InBounds(x, y) ? GetPixel(x, y) : null;
    public Color? GetPixelAtPointSafe(PointI32 point) => GetPixelSafe(point.X, point.Y);
    public void SetPixel(int x, int y, Color color) => SetPixelAt(checked(y * Width + x), color);
    public void SetPixel(nuint x,nuint y,Color color) => SetPixelAt(RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt(y,_width),x),color);
    public void SetPixelAt(nuint index,Color color)
    {
        var i=NativeByteOffset(index);
        _pixels[i]=color.R;_pixels[i+1]=color.G;_pixels[i+2]=color.B;_pixels[i+3]=color.A;
    }
    public void SetPixelAt(int index, Color color)
    {
        var i = checked(index * 4);
        _pixels[i] = color.R; _pixels[i + 1] = color.G; _pixels[i + 2] = color.B; _pixels[i + 3] = color.A;
    }
    private int NativeByteOffset(nuint index)
    {
        var offset=RustArithmetic.MultiplyNUInt(index,4);
        var last=RustArithmetic.AddNUInt(offset,3);
        if(last>=(nuint)_pixels.Length)throw new IndexOutOfRangeException("Pixel index is outside the image buffer.");
        return (int)offset;
    }
    public ColorImageIter Iter() => new(this);
    public IEnumerable<Color> PixelsAsColors()
    {
        var iterator = Iter();
        while (iterator.Next() is { } color) yield return color;
    }
    public BinaryImage ToBinaryImage(Func<Color, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        var image = new BinaryImage(_width, _height);
        for (nuint y = 0; y < _height; y++)
            for (nuint x = 0; x < _width; x++)
                image.SetPixel(x, y, predicate(GetPixel(x, y)));
        return image;
    }

    public Color SamplePixelAt(PointF32 point) => ImageSampling.BilinearInterpolate(this, point);
    public Color? SamplePixelAtSafe(PointF32 point) => ImageSampling.BilinearInterpolateSafe(this, point);
    internal byte[] CopyPixels() => (byte[])_pixels.Clone();
    private bool InBounds(int x, int y) => x >= 0 && y >= 0 && (nuint)x < _width && (nuint)y < _height;
}

/// <summary>Single-pass row-major pixel iterator returned by <see cref="ColorImage.Iter"/>.</summary>
public sealed class ColorImageIter
{
    private readonly ColorImage _image;
    private readonly nuint _stop;
    private nuint _current;

    internal ColorImageIter(ColorImage image)
    {
        _image = image;
        _stop = RustArithmetic.MultiplyNUInt(image.WidthUSize, image.HeightUSize);
    }

    /// <summary>Returns the next pixel or null after the image is exhausted.</summary>
    public Color? Next() => _current < _stop ? _image.GetPixelAt(_current++) : null;
}
