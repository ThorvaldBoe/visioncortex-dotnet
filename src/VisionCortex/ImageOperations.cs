namespace VisionCortex;

public sealed partial class BinaryImage
{
    /// <summary>Element-wise boolean convenience operation; the Rust-compatible byte API is <see cref="Operation"/>.</summary>
    public BinaryImage PixelOperation(BinaryImage other, Func<bool, bool, bool> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        EnsureSameDimensions(other);
        var result = new BinaryImage(WidthUSize, HeightUSize);
        for (var i = 0; i < _pixels.Length; i++) result._pixels[i] = operation(_pixels[i], other._pixels[i]);
        return result;
    }
    /// <summary>Applies an operator to the BitVec-compatible packed bytes, including final-byte padding.</summary>
    public BinaryImage Operation(BinaryImage other, Func<byte, byte, byte> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        EnsureSameDimensions(other);
        var left = ToBitBytes(_pixels); var right = ToBitBytes(other._pixels);
        var output = new byte[left.Length];
        for (var i = 0; i < output.Length; i++) output[i] = operation(left[i], right[i]);
        return FromBitBytes(WidthUSize, HeightUSize, output);
    }

    public BinaryImage OperationBytes(BinaryImage other, Func<byte, byte, byte> operation) => Operation(other, operation);

    public BinaryImage Diff(BinaryImage other) => Operation(other, static (a,b)=>(byte)(a^b));
    public BinaryImage Union(BinaryImage other) => Operation(other, static (a,b)=>(byte)(a|b));
    public BinaryImage Intersect(BinaryImage other) => Operation(other, static (a,b)=>(byte)(a&b));
    public BinaryImage Difference(BinaryImage other) => Diff(other);
    public nuint DiffAndCount(BinaryImage other)
    {
        EnsureSameDimensions(other);
        var left = ToBitBytes(_pixels);
        var right = ToBitBytes(other._pixels);
        nuint count = 0;
        for (var i = 0; i < left.Length; i++)
            count += (nuint)System.Numerics.BitOperations.PopCount((uint)(left[i] ^ right[i]));
        return count;
    }
    public uint ClusteredDiff(BinaryImage other) => Diff(other).Significance(Area, uint.MaxValue);

    /// <summary>Computes the upstream cluster and skeleton weighted difference score.</summary>
    public uint Significance(ulong area, uint threshold)
    {
        var clusters = ToClusters(false);
        ulong diff = 0;
        const ulong scale = 4UL * 128 * 128;
        var divisor = unchecked(area * (ulong)Width);
        var thresholdValue = unchecked((ulong)threshold * divisor);
        foreach (var cluster in clusters.Items)
        {
            var mask = cluster.ToBinaryImage();
            var boundaryLength = Shape.ImageBoundaryList(mask).Count;
            var skeleton = mask.ToSkeleton();
            var mean = skeleton.Stat.Mean <= 0 ? 0UL : skeleton.Stat.Mean >= ulong.MaxValue ? ulong.MaxValue : (ulong)skeleton.Stat.Mean;
            var contribution = unchecked(scale * (ulong)cluster.Size * mean * (ulong)skeleton.Stat.Count / (ulong)boundaryLength);
            diff = unchecked(diff + contribution);
            if (diff >= thresholdValue) break;
        }
        if (divisor == 0) throw new DivideByZeroException();
        return unchecked((uint)(diff / divisor));
    }
    public static uint Popcount(uint value) => (uint)System.Numerics.BitOperations.PopCount(value);
    private void EnsureSameDimensions(BinaryImage other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if(WidthUSize!=other.WidthUSize||HeightUSize!=other.HeightUSize)throw new ArgumentException("Image dimensions must match.",nameof(other));
    }
    public BoundingRect GetBoundingRect()
    {
        var rect = new BoundingRect();
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                if (GetPixel(x, y)) rect.AddXY(x, y);
        return rect;
    }

    public BinaryImage Crop() => CropWithRect(GetBoundingRect());

    public BinaryImage CropWithRect(BoundingRect rect)
    {
        var result = new BinaryImage(rect.Width, rect.Height);
        for (var y = rect.Top; y < rect.Bottom; y++)
            for (var x = rect.Left; x < rect.Right; x++)
                if (GetPixel(x, y)) result.SetPixel(x - rect.Left, y - rect.Top, true);
        return result;
    }

    public BinaryImage Uncrop(int width, int height)
    {
        var offsetX = RustArithmetic.SubtractNUInt((nuint)width, (nuint)Width) >> 1;
        var offsetY = RustArithmetic.SubtractNUInt((nuint)height, (nuint)Height) >> 1;
        var result = new BinaryImage(width, height);
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                if (GetPixel(x, y))
                {
                    var destinationX = RustArithmetic.AddNUInt((nuint)x, offsetX);
                    var destinationY = RustArithmetic.AddNUInt((nuint)y, offsetY);
                    if (destinationX >= (nuint)width || destinationY >= (nuint)height)
                        throw new IndexOutOfRangeException("Pixel coordinates are outside the image.");
                    result.SetPixel((int)destinationX, (int)destinationY, true);
                }
        return result;
    }

    public BinaryImage Uncrop(nuint width,nuint height)
    {
        var offsetX=RustArithmetic.SubtractNUInt(width,(nuint)Width)>>1;
        var offsetY=RustArithmetic.SubtractNUInt(height,(nuint)Height)>>1;
        var result=new BinaryImage(width,height);
        for(var y=0;y<Height;y++)
        for(var x=0;x<Width;x++)
            if(GetPixel(x,y))
            {
                var destinationX=RustArithmetic.AddNUInt((nuint)x,offsetX);
                var destinationY=RustArithmetic.AddNUInt((nuint)y,offsetY);
                if(destinationX>=width||destinationY>=height)throw new IndexOutOfRangeException("Pixel coordinates are outside the image.");
                result.SetPixel(destinationX,destinationY,true);
            }
        return result;
    }

    public BinaryImage Negative()
    {
        var bytes = ToBitBytes(_pixels);
        for (var i = 0; i < bytes.Length; i++) bytes[i] = (byte)~bytes[i];
        return FromBitBytes(WidthUSize, HeightUSize, bytes);
    }

    /// <summary>Expands set pixels using the pinned version's circular-brush stroke.</summary>
    public BinaryImage Stroke(uint size)
    {
        var sizeInt = checked((int)size);
        var newWidth = RustArithmetic.AddNUInt(WidthUSize, size);
        var newHeight = RustArithmetic.AddNUInt(HeightUSize, size);
        var result = new BinaryImage(newWidth, newHeight);
        var ox = sizeInt >> 1;
        var radius = sizeInt >> 1;
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            if (!GetPixel(x, y)) continue;
            for (var yy = -radius; yy < radius; yy++)
            for (var xx = -radius; xx < radius; xx++)
                if ((int)Math.Sqrt((long)xx * xx + (long)yy * yy) < radius)
                    result.SetPixel(x + xx + ox, y + yy + ox, true);
        }
        return result;
    }

    public ColorImage ToColorImage()
    {
        var image = new ColorImage(WidthUSize, HeightUSize);
        for (nuint y = 0; y < HeightUSize; y++)
            for (nuint x = 0; x < WidthUSize; x++)
                image.SetPixel(x, y, GetPixel(x, y) ? Color.Black : Color.White);
        return image;
    }
}
