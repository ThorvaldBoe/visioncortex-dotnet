namespace VisionCortex;

/// <summary>Inclusive bottom-right summed-area table over integer mean RGB intensity.</summary>
public sealed class SummedAreaTable
{
    private readonly uint[] _sums;
    private readonly nuint _width;
    private readonly nuint _height;
    private int WidthI32 => unchecked((int)_width);
    private int HeightI32 => unchecked((int)_height);
    public int Width => checked((int)_width);
    public int Height => checked((int)_height);
    public nuint WidthUSize => _width;
    public nuint HeightUSize => _height;
    public IReadOnlyList<uint> Sums => _sums;

    private SummedAreaTable(nuint width, nuint height, uint[] sums) { _width = width; _height = height; _sums = sums; }

    public static SummedAreaTable FromColorImage(ColorImage image)
    {
        var width = image.WidthUSize; var height = image.HeightUSize;
        var area = RustArithmetic.MultiplyNUInt(width, height);
        if (area == 0) return new(width, height, []);
        var widthI32 = checked((int)width); var heightI32 = checked((int)height);
        var sums = new uint[checked((int)area)];
        for (var y = 0; y < heightI32; y++)
        for (var x = 0; x < widthI32; x++)
        {
            var upLeft = Get(sums, widthI32, x - 1, y - 1);
            var up = Get(sums, widthI32, x, y - 1);
            var left = Get(sums, widthI32, x - 1, y);
            var value = image.GetPixel(x, y).MeanRgb;
            sums[y * widthI32 + x] = RustArithmetic.SubtractU32(RustArithmetic.AddU32(RustArithmetic.AddU32(up, left), value), upLeft);
        }
        return new(width, height, sums);
    }

    public uint GetBottomRightSum(int x, int y) => Get(_sums, WidthI32, x, y, WidthI32, HeightI32);
    public uint GetRegionSum(PointI32 topLeft, PointI32 bottomRight)
    {
        if (topLeft.X > bottomRight.X || topLeft.Y > bottomRight.Y)
            throw new ArgumentException("Top left and bottom right points are invalid.");
        var left = GetBottomRightSum(RustArithmetic.SubtractI32(topLeft.X, 1), bottomRight.Y);
        var up = GetBottomRightSum(bottomRight.X, RustArithmetic.SubtractI32(topLeft.Y, 1));
        var overlap = GetBottomRightSum(RustArithmetic.SubtractI32(topLeft.X, 1), RustArithmetic.SubtractI32(topLeft.Y, 1));
        var total = GetBottomRightSum(bottomRight.X, bottomRight.Y);
        return RustArithmetic.SubtractU32(RustArithmetic.SubtractU32(RustArithmetic.AddU32(total, overlap), left), up);
    }
    public uint GetRegionSum(int x, int y, int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "Region dimensions must be positive.");
        var right = unchecked((int)((long)x + width - 1));
        var bottom = unchecked((int)((long)y + height - 1));
        return GetRegionSum(new(x, y), new(right, bottom));
    }
    public double GetRegionMean(PointI32 topLeft, PointI32 bottomRight)
    {
        var width = RustArithmetic.AddI32(RustArithmetic.SubtractI32(bottomRight.X, topLeft.X), 1);
        var height = RustArithmetic.AddI32(RustArithmetic.SubtractI32(bottomRight.Y, topLeft.Y), 1);
        var x = unchecked((nuint)(nint)topLeft.X);
        var y = unchecked((nuint)(nint)topLeft.Y);
        var w = unchecked((nuint)(nint)width);
        var h = unchecked((nuint)(nint)height);
        var right = unchecked((int)(nint)RustArithmetic.SubtractNUInt(RustArithmetic.AddNUInt(x, w), 1));
        var bottom = unchecked((int)(nint)RustArithmetic.SubtractNUInt(RustArithmetic.AddNUInt(y, h), 1));
        var sum = GetRegionSum(topLeft, new(right, bottom));
        return sum / (double)RustArithmetic.MultiplyNUInt(w, h);
    }
    public double GetRegionMean(int x, int y, int width, int height) => (double)GetRegionSum(x, y, width, height) / (width * (double)height);

    /// <summary>Queries the region using Rust's pointer-sized unsigned coordinates and dimensions.</summary>
    public uint GetRegionSum(nuint x, nuint y, nuint width, nuint height)
    {
        var right = RustArithmetic.SubtractNUInt(RustArithmetic.AddNUInt(x, width), 1);
        var bottom = RustArithmetic.SubtractNUInt(RustArithmetic.AddNUInt(y, height), 1);
        return GetRegionSum(new(unchecked((int)x), unchecked((int)y)),
            new(unchecked((int)right), unchecked((int)bottom)));
    }

    /// <summary>Computes the mean using Rust's pointer-sized unsigned region arithmetic.</summary>
    public double GetRegionMean(nuint x, nuint y, nuint width, nuint height)
    {
        var sum = GetRegionSum(x, y, width, height);
        return sum / (double)RustArithmetic.MultiplyNUInt(width, height);
    }

    private static uint Get(uint[] sums, int stride, int x, int y, int width = int.MaxValue, int height = int.MaxValue) =>
        x >= 0 && y >= 0 && x < width && y < height ? sums[checked(y * stride + x)] : 0;
}
