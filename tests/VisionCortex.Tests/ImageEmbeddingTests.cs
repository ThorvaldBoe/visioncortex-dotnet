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
        Assert.Equal(((nuint)128, (nuint)128), ImageEmbedding.IdealImageSize(nuint.MaxValue, nuint.MaxValue));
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

        var noisy = new ColorImage(128, 128);
        uint state = 0x00C0FFEE;
        for (var y = 0; y < 128; y++)
        for (var x = 0; x < 128; x++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            noisy.SetPixel(x, y, new Color((byte)state, (byte)(state >> 8), (byte)(state >> 16)));
        }
        Capture(rows, "seeded-noise", noisy);

        var noisySecond = new ColorImage(128, 128);
        uint secondState = 0x6D2B79F5;
        for (var y = 0; y < 128; y++)
        for (var x = 0; x < 128; x++)
        {
            secondState ^= secondState << 13;
            secondState ^= secondState >> 17;
            secondState ^= secondState << 5;
            noisySecond.SetPixel(x, y, new Color((byte)secondState, (byte)(secondState >> 8), (byte)(secondState >> 16)));
        }
        Capture(rows, "seeded-noise-second", noisySecond);

        var actual = string.Join('\n', rows) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Embedding", "full-output.snap"));
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void LoadedEmbeddingAccessorAndDecodeBoundariesMatchPinnedRustFailuresAndPixels()
    {
        static string Capture<T>(Func<T> action)
        {
            try { return action() is { } value ? value.ToString() ?? "returned" : "returned"; }
            catch (Exception) { return "panic"; }
        }

        static string Hex(IEnumerable<byte> values) => Convert.ToHexString(values.ToArray());
        static void AppendDecoded(List<string> lines, string name, ColorImage image)
        {
            var bytes = new byte[128 * 128 * 3];
            var index = 0;
            for (var y = 0; y < 128; y++)
            for (var x = 0; x < 128; x++)
            {
                var color = image.GetPixel(x, y);
                bytes[index++] = color.R;
                bytes[index++] = color.G;
                bytes[index++] = color.B;
            }
            for (var chunk = 0; chunk * 512 < bytes.Length; chunk++)
                lines.Add($"decoded|{name}|{chunk:000}|{Convert.ToHexString(bytes.AsSpan(chunk * 512, Math.Min(512, bytes.Length - chunk * 512)))}");
        }

        var lines = new List<string>();
        foreach (var length in new[] { 0, 1, 2, 3, 14, 15, 62, 63, 49151, 49152, 49153, 65535, 65536, 1_048_577, 1_048_578, 2_097_154, 4_194_305, 16_777_217 })
        {
            var name = $"n{length}";
            var values = Enumerable.Range(0, length).Select(static index => unchecked((byte)index)).ToArray();
            var embedding = ImageEmbedding.Load(values);
            var value0 = Capture(() =>
            {
                var color = embedding.Value0th();
                return $"{color.R},{color.G},{color.B}";
            });
            var values1 = Capture(() => Hex(embedding.Values1st()));
            var values2 = Capture(() => Hex(embedding.Values2nd()));
            lines.Add($"access|{name}|value0={value0}|values1={values1}|values2={values2}");
            try
            {
                var decoded = embedding.Decode();
                lines.Add($"decode|{name}|returned");
                AppendDecoded(lines, name, decoded);
            }
            catch (Exception)
            {
                lines.Add($"decode|{name}|panic");
            }
        }
        var spiral = string.Join(';', new SpiralWalker(128).Take(8).Select(static point => $"{point.X},{point.Y}"));
        lines.Add($"spiral-first|{spiral}");
        foreach (var size in new[] { 3, 5, 7, 9, 16 })
        {
            var points = string.Join(';', new SpiralWalker(size).Select(static point => $"{point.X},{point.Y}"));
            lines.Add($"spiral|{size}|{points}");
        }
        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Embedding", "malformed-access.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
