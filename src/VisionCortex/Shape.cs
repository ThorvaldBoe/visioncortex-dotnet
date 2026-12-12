namespace VisionCortex;

/// <summary>A conceptual object represented by a binary image.</summary>
public sealed class Shape
{
    public BinaryImage Image { get; }
    public Shape(BinaryImage image) => Image = image ?? throw new ArgumentNullException(nameof(image));
    public static Shape From(BinaryImage image) => new(image);
    public BoundingRect Rect => new(0, 0, Image.Width, Image.Height);

    public BinaryImage ImageBoundary() => ImageBoundary(Image);
    public (BinaryImage Boundary, PointI32? First, uint Length) ImageBoundaryAndPositionLength() => ImageBoundaryAndPositionLength(Image);

    public static BinaryImage ImageBoundary(BinaryImage image) => ImageBoundaryAndPositionLength(image).Boundary;

    public static (BinaryImage Boundary, PointI32? First, uint Length) ImageBoundaryAndPositionLength(BinaryImage image)
    {
        var boundary = new BinaryImage(image.Width, image.Height);
        PointI32? first = null;
        uint length = 0;
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
        {
            if (!image.GetPixel(x, y) ||
                image.GetPixelSafe(x - 1, y) && image.GetPixelSafe(x + 1, y) &&
                image.GetPixelSafe(x, y - 1) && image.GetPixelSafe(x, y + 1)) continue;
            first ??= new PointI32(x, y);
            boundary.SetPixel(x, y, true);
            length++;
        }
        return (boundary, first, length);
    }

    public static List<PointI32> ImageBoundaryList(BinaryImage image) => ImageBoundaryListTranspose(image, false);

    public static List<PointI32> ImageBoundaryListTranspose(BinaryImage image, bool transpose)
    {
        var result = new List<PointI32>();
        if (transpose)
        {
            for (var x = 0; x < image.Width; x++)
            for (var y = 0; y < image.Height; y++)
                if (IsBoundary(image, x, y)) result.Add(new(x, y));
        }
        else
        {
            for (var y = 0; y < image.Height; y++)
            for (var x = 0; x < image.Width; x++)
                if (IsBoundary(image, x, y)) result.Add(new(x, y));
        }
        return result;
    }

    private static bool IsBoundary(BinaryImage image, int x, int y) => image.GetPixel(x, y) &&
        (!image.GetPixelSafe(x - 1, y) || !image.GetPixelSafe(x + 1, y) ||
         !image.GetPixelSafe(x, y - 1) || !image.GetPixelSafe(x, y + 1));
}
