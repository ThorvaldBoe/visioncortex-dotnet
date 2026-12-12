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
}
