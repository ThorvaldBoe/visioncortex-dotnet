using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ImageEmbeddingTests
{
    [Fact]
    public void SparseRedFixtureMatchesPinnedPyramidLayersAndDecode()
    {
        var image = new ColorImage(128, 128);
        image.SetPixel(55, 55, Color.Red);
        for (var x = 56; x < 64; x++)
        for (var y = 56; y < 64; y++) image.SetPixel(x, y, Color.Red);

        var embedding = ImageEmbedding.Encode(image);
        Assert.Equal(65535, embedding.Values.Count);
        Assert.Equal(new Color(1, 0, 0), embedding.Value0th());
        Assert.Equal(12, embedding.Values1st().Length);
        Assert.Equal(new byte[] { 4, 0, 0 }, embedding.Values1st()[..3]);
        Assert.Equal(new byte[] { 16, 0, 0 }, embedding.Values2nd()[..3]);
        var decoded = embedding.Decode();
        for (var y = 0; y < 128; y++)
        for (var x = 0; x < 128; x++)
        {
            var source = image.GetPixel(x, y);
            var output = decoded.GetPixel(x, y);
            Assert.Equal((source.R, source.G, source.B), (output.R, output.G, output.B));
            Assert.Equal(byte.MaxValue, output.A);
        }
    }

    [Fact]
    public void EmbeddingRequiresCanonicalDimensionsAndMalformedLoadFailsOnAccess()
    {
        Assert.Equal((128, 128), ImageEmbedding.IdealImageSize(3, 5));
        Assert.Throws<ArgumentException>(() => ImageEmbedding.Encode(new ColorImage(2, 2)));
        Assert.Throws<IndexOutOfRangeException>(() => ImageEmbedding.Load([1, 2]).Value0th());
        Assert.Throws<IndexOutOfRangeException>(() => ImageEmbedding.Load(new byte[10]).Decode());
    }

    [Fact]
    public void EmbeddingAndDecodedPixelsMatchCompletePinnedRustByteOutputs()
    {
        static void AppendOutput(List<string> lines, string name, string kind, IEnumerable<byte> values)
        {
            var hex = Convert.ToHexString(values.ToArray());
            for (var index = 0; index * 1024 < hex.Length; index++)
                lines.Add($"{name}|{kind}|{index:000}|{hex.Substring(index * 1024, Math.Min(1024, hex.Length - index * 1024))}");
        }

        static void Capture(List<string> lines, string name, ColorImage image)
        {
            var embedding = ImageEmbedding.Encode(image);
            AppendOutput(lines, name, "embedding", embedding.Values);
            var decoded = embedding.Decode();
            var pixels = new byte[128 * 128 * 3];
            var index = 0;
            for (var y = 0; y < 128; y++)
            for (var x = 0; x < 128; x++)
            {
                var color = decoded.GetPixel(x, y);
                pixels[index++] = color.R;
                pixels[index++] = color.G;
                pixels[index++] = color.B;
            }
            AppendOutput(lines, name, "decoded-row-major", pixels);
        }

        var rows = new List<string>();
        var patterned = new ColorImage(128, 128);
        for (var y = 0; y < 128; y++)
        for (var x = 0; x < 128; x++)
            patterned.SetPixel(x, y, new Color((byte)((x * 17 + y * 31) % 256),
                (byte)((x * 7 + y * 11 + 13) % 256), (byte)((x * 3 + y * 5 + 19) % 256)));
        Capture(rows, "patterned", patterned);

        var sparse = new ColorImage(128, 128);
        sparse.SetPixel(55, 55, Color.Red);
        for (var x = 56; x < 64; x++)
        for (var y = 56; y < 64; y++) sparse.SetPixel(x, y, Color.Red);
        Capture(rows, "sparse-hotspot", sparse);

        var actual = string.Join('\n', rows) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Embedding", "full-output.snap"));
        Assert.Equal(fixture, actual);
    }
}
