namespace VisionCortex;

/// <summary>Image-space shape operations needed by component and color clustering.</summary>
public static class Shape
{
    public static List<PointI32> ImageBoundaryList(BinaryImage image) => ImageBoundaryListTranspose(image, false);

    public static List<PointI32> ImageBoundaryListTranspose(BinaryImage image, bool transpose)
    {
        var boundary = new List<PointI32>();
        if (!transpose)
        {
            for (var y = 0; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
                if (IsBoundary(image, x, y)) boundary.Add(new(x, y));
        }
        else
        {
            for (var x = 0; x < image.Width; x++)
            for (var y = 0; y < image.Height; y++)
                if (IsBoundary(image, x, y)) boundary.Add(new(x, y));
        }
        return boundary;
    }

    private static bool IsBoundary(BinaryImage image, int x, int y) => image.GetPixel(x, y)
        && (!image.GetPixelSafe(x - 1, y) || !image.GetPixelSafe(x + 1, y)
            || !image.GetPixelSafe(x, y - 1) || !image.GetPixelSafe(x, y + 1));
}
