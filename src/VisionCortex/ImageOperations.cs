namespace VisionCortex;

public sealed partial class BinaryImage
{
    public BinaryImage Operation(BinaryImage other, Func<bool, bool, bool> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        EnsureSameDimensions(other);
        var result = new BinaryImage(Width, Height);
        for (var i = 0; i < checked(Width * Height); i++) result._pixels[i] = operation(_pixels[i], other._pixels[i]);
        return result;
    }
    public BinaryImage Diff(BinaryImage other) => Operation(other, static (a,b)=>a!=b);
    public BinaryImage Union(BinaryImage other) => Operation(other, static (a,b)=>a||b);
    public BinaryImage Intersect(BinaryImage other) => Operation(other, static (a,b)=>a&&b);
    public BinaryImage Difference(BinaryImage other) => Diff(other);
    public int DiffAndCount(BinaryImage other)
    {
        EnsureSameDimensions(other);var count=0;
        for(var i=0;i<checked(Width*Height);i++)if(_pixels[i]!=other._pixels[i])count++;
        return count;
    }
    public static uint Popcount(uint value) => (uint)System.Numerics.BitOperations.PopCount(value);
    private void EnsureSameDimensions(BinaryImage other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if(Width!=other.Width||Height!=other.Height)throw new ArgumentException("Image dimensions must match.",nameof(other));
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
        var offsetX = (width - Width) >> 1;
        var offsetY = (height - Height) >> 1;
        var result = new BinaryImage(width, height);
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                if (GetPixel(x, y)) result.SetPixel(x + offsetX, y + offsetY, true);
        return result;
    }

    public BinaryImage Negative()
    {
        var result = new BinaryImage(Width, Height);
        for (var i = 0; i < checked(Width * Height); i++) result.SetPixelIndex(i, !_pixels[i]);
        return result;
    }

    /// <summary>Expands set pixels using the pinned version's circular-brush stroke.</summary>
    public BinaryImage Stroke(uint size)
    {
        var sizeInt = checked((int)size);
        var newWidth = checked(Width + sizeInt);
        var newHeight = checked(Height + sizeInt);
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
        var image = new ColorImage(Width, Height);
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                image.SetPixel(x, y, GetPixel(x, y) ? Color.Black : Color.White);
        return image;
    }
}
