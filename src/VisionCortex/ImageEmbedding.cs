namespace VisionCortex;

/// <summary>RGB image pyramid embedding from the VisionCortex 0.9.3 image module.</summary>
public sealed class ImageEmbedding
{
    public const int SideLength = 128;
    private readonly byte[] _values;
    public IReadOnlyList<byte> Values => _values;

    private ImageEmbedding(byte[] values) => _values = values;

    public static (int Width, int Height) IdealImageSize(int width, int height) => (SideLength, SideLength);
    public static (nuint Width, nuint Height) IdealImageSize(nuint width, nuint height) => ((nuint)SideLength, (nuint)SideLength);

    public static ImageEmbedding Encode(ColorImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        if (image.Width != SideLength || image.Height != SideLength)
            throw new ArgumentException($"ImageEmbedding.encode requires a {SideLength}x{SideLength} image.", nameof(image));

        var pyramid = new List<ColorImage>();
        var current = image;
        while (current.Width != 1 && current.Height != 1)
        {
            pyramid.Add(current);
            var width = current.Width / 2;
            var height = current.Height / 2;
            var parent = current;
            current = new ColorImage(width, height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                current.SetPixel(x, y, Color.Average4(parent.GetPixel(x * 2, y * 2),
                    parent.GetPixel(x * 2, y * 2 + 1), parent.GetPixel(x * 2 + 1, y * 2),
                    parent.GetPixel(x * 2 + 1, y * 2 + 1)));
        }
        pyramid.Add(current);

        var values = new byte[3 * (1 + 4 + 16 + 64 + 256 + 1024 + 4096 + 16384)];
        var offset = 0;
        foreach (var layer in pyramid.AsEnumerable().Reverse())
        foreach (var point in new SpiralWalker(layer.Width))
        {
            var color = layer.GetPixel(point.X, point.Y);
            values[offset++] = color.R;
            values[offset++] = color.G;
            values[offset++] = color.B;
        }
        return new ImageEmbedding(values);
    }

    public ColorImage Decode()
    {
        var start = checked(_values.Length - SideLength * SideLength * 3);
        var image = new ColorImage(SideLength, SideLength);
        var i = start;
        foreach (var point in new SpiralWalker(SideLength))
            image.SetPixel(point.X, point.Y, new(_values[i++], _values[i++], _values[i++]));
        return image;
    }

    public Color Value0th() => new(_values[0], _values[1], _values[2]);

    public byte[] Values1st()
    {
        var result = new byte[12];
        Array.Copy(_values, 3, result, 0, result.Length);
        return result;
    }

    public byte[] Values2nd()
    {
        var result = new byte[48];
        Array.Copy(_values, 15, result, 0, result.Length);
        return result;
    }

    public static ImageEmbedding Load(IEnumerable<byte> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new ImageEmbedding(values.ToArray());
    }
}
