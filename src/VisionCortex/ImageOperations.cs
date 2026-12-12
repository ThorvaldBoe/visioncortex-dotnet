namespace VisionCortex;

public sealed partial class BinaryImage
{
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

    public ColorImage ToColorImage()
    {
        var image = new ColorImage(Width, Height);
        for (var y = 0; y < Height; y++)
            for (var x = 0; x < Width; x++)
                image.SetPixel(x, y, GetPixel(x, y) ? Color.Black : Color.White);
        return image;
    }
}
