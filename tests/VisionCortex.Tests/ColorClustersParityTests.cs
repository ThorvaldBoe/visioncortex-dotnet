using System.Globalization;
using System.Text;
using VisionCortex;
using VisionCortex.ColorClusters;
using Xunit;

namespace VisionCortex.Tests;

public sealed partial class ColorClusterRunnerTests
{
    [Theory]
    [InlineData("blocks_flat")]
    [InlineData("blocks_default")]
    [InlineData("blocks_batch7")]
    [InlineData("blocks_hier4")]
    [InlineData("blocks_hier64")]
    [InlineData("checker_default")]
    [InlineData("checker_tuned")]
    [InlineData("diagonal_off")]
    [InlineData("diagonal_on")]
    [InlineData("gradient_default")]
    [InlineData("gradient_diagonal")]
    [InlineData("gradient_noise")]
    [InlineData("halves")]
    [InlineData("keyed_keep")]
    [InlineData("keyed_discard")]
    [InlineData("nested_squares")]
    [InlineData("nested_squares_no_hollow")]
    [InlineData("radial_diagonal")]
    [InlineData("random_64")]
    [InlineData("random_default")]
    [InlineData("random_high_deepen")]
    [InlineData("random_loose")]
    [InlineData("random_tight")]
    [InlineData("solid")]
    [InlineData("stripes_v")]
    [InlineData("thin_lines")]
    [InlineData("thin_lines_minarea0")]
    [InlineData("checker_batch1")]
    public void ColorClusteringMatchesPinnedRustGoldenSnapshot(string name)
    {
        var (image, config) = ParityCase(name);
        var result = new Runner(config, image).Run();
        var actual = Snapshot(name, result.View());
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "ColorClusters", name + ".snap");
        var expected = File.ReadAllText(fixture, Encoding.UTF8);
        var svgMarker = expected.IndexOf("svg:\n", StringComparison.Ordinal);
        if (svgMarker >= 0) expected = expected[..svgMarker];
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SolidClusterAboveU16PixelCountMatchesEveryPinnedOutputValue()
    {
        var image = new ColorImage(257, 257);
        var color = new Color(90, 140, 190);
        for (var y = 0; y < 257; y++)
            for (var x = 0; x < 257; x++) image.SetPixel(x, y, color);

        var result = new Runner(new RunnerConfig(), image).Run();
        var actual = Snapshot("solid_257_area_boundary", result.View());
        var fixture = Path.Combine(AppContext.BaseDirectory, "Fixtures", "ColorClusters", "solid_257_area_boundary.snap");
        Assert.Equal(File.ReadAllText(fixture, Encoding.UTF8), actual);
    }

    private static (ColorImage Image, RunnerConfig Config) ParityCase(string name)
    {
        var config = new RunnerConfig();
        switch (name)
        {
            case "blocks_flat": config = config with { Hierarchical = 0 }; return (Blocks(48, 48, 8), config);
            case "blocks_default": return (Blocks(48, 48, 8), config);
            case "blocks_batch7": config = config with { BatchSize = 7 }; return (Blocks(48, 48, 8), config);
            case "blocks_hier4": config = config with { Hierarchical = 4 }; return (Blocks(48, 48, 8), config);
            case "blocks_hier64": config = config with { Hierarchical = 64 }; return (Blocks(48, 48, 8), config);
            case "checker_default": return (Checker(48, 48, 4), config);
            case "checker_tuned":
                config = config with { DeepenDiff = 16, HollowNeighbours = 2, GoodMinArea = 4, GoodMaxArea = 64 };
                return (Checker(48, 48, 4), config);
            case "diagonal_off": return (Diagonal(48, 48, 3), config);
            case "diagonal_on": config = config with { Diagonal = true }; return (Diagonal(48, 48, 3), config);
            case "gradient_default": return (Gradient(48, 40), config);
            case "gradient_diagonal": config = config with { Diagonal = true }; return (Gradient(48, 40), config);
            case "gradient_noise": return (GradientNoise(48, 40, 0xdeadbeef), config);
            case "halves": return (Halves(48, 40), config);
            case "keyed_keep":
                config = config with { KeyColor = new(10, 200, 10), KeyingAction = KeyingAction.Keep };
                return (Keyed(48, 48, config.KeyColor), config);
            case "keyed_discard":
                config = config with { KeyColor = new(10, 200, 10), KeyingAction = KeyingAction.Discard };
                return (Keyed(48, 48, config.KeyColor), config);
            case "nested_squares": return (NestedSquares(48, 48, 4), config);
            case "nested_squares_no_hollow":
                config = config with { HollowNeighbours = 0 };
                return (NestedSquares(48, 48, 4), config);
            case "radial_diagonal": config = config with { Diagonal = true }; return (Radial(48, 48, 5), config);
            case "random_64": return (RandomImage(64, 64, 0xfeedface), config);
            case "random_default": return (RandomImage(48, 48, 0x12345678), config);
            case "random_high_deepen": config = config with { DeepenDiff = 100000 }; return (RandomImage(48, 48, 0x0badf00d), config);
            case "random_loose": config = config with { IsSameColorA = 5, IsSameColorB = 2 }; return (RandomImage(48, 48, 0x12345678), config);
            case "random_tight": config = config with { IsSameColorA = 2, IsSameColorB = 0 }; return (RandomImage(48, 48, 0x0badf00d), config);
            case "solid": return (Solid(40, 40, new(90, 140, 190)), config);
            case "stripes_v": return (StripesV(48, 40, 3), config);
            case "thin_lines": return (ThinLines(48, 48, 6), config);
            case "thin_lines_minarea0":
                config = config with { GoodMinArea = 0 };
                return (ThinLines(48, 48, 6), config);
            case "checker_batch1": config = config with { BatchSize = 1 }; return (Checker(32, 32, 4), config);
            default: throw new ArgumentOutOfRangeException(nameof(name));
        }
    }

    private static ColorImage Blocks(int width, int height, int block)
    {
        Color[] palette = [new(220, 30, 30), new(30, 220, 30), new(30, 30, 220), new(220, 220, 30),
            new(30, 220, 220), new(220, 30, 220), new(240, 240, 240), new(20, 20, 20)];
        var image = new ColorImage(width, height);
        var cols = (width + block - 1) / block;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, palette[((y / block) * cols + x / block) % palette.Length]);
        return image;
    }

    private static ColorImage Checker(int width, int height, int cell)
    {
        var image = new ColorImage(width, height);
        var a = new Color(15, 15, 15); var b = new Color(235, 235, 235);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, ((x / cell + y / cell) % 2 == 0) ? a : b);
        return image;
    }

    private static ColorImage Gradient(int width, int height)
    {
        var image = new ColorImage(width, height);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                image.SetPixel(x, y, new((byte)(x * 255 / Math.Max(width, 1)), (byte)(y * 255 / Math.Max(height, 1)),
                    (byte)((x + y) * 255 / Math.Max(width + height, 1))));
        return image;
    }

    private static ColorImage Diagonal(int width, int height, int period)
    {
        var image = new ColorImage(width, height); var a = new Color(200, 40, 40); var b = new Color(40, 40, 200);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, ((x + y) / period % 2 == 0) ? a : b);
        return image;
    }

    private static ColorImage RandomImage(int width, int height, ulong seed)
    {
        var image = new ColorImage(width, height); var state = seed;
        byte Next()
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return (byte)(state >> 56);
        }
        static byte Quantize(byte value) => (byte)(value / 64 * 64);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, new(Quantize(Next()), Quantize(Next()), Quantize(Next())));
        return image;
    }

    private static ColorImage GradientNoise(int width, int height, ulong seed)
    {
        var image = new ColorImage(width, height); var state = seed;
        int Jitter()
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return (int)(state >> 58) - 16;
        }
        static byte Clamp(int value) => (byte)Math.Clamp(value, 0, 255);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var basis = x * 255 / Math.Max(width, 1);
                image.SetPixel(x, y, new(Clamp(basis + Jitter()), Clamp(y * 255 / Math.Max(height, 1) + Jitter()), Clamp(128 + Jitter())));
            }
        return image;
    }

    private static ColorImage Halves(int width, int height)
    {
        var image = new ColorImage(width, height); var a = new Color(200, 60, 60); var b = new Color(60, 60, 200);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, x < width / 2 ? a : b);
        return image;
    }

    private static ColorImage NestedSquares(int width, int height, int ring)
    {
        var image = new ColorImage(width, height); var a = new Color(230, 230, 230); var b = new Color(25, 25, 25);
        var cx = width / 2; var cy = height / 2;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var distance = Math.Max(Math.Abs(x - cx), Math.Abs(y - cy));
                image.SetPixel(x, y, distance / ring % 2 == 0 ? a : b);
            }
        return image;
    }

    private static ColorImage Radial(int width, int height, int ring)
    {
        var image = new ColorImage(width, height); var a = new Color(40, 200, 120); var b = new Color(200, 40, 120);
        var cx = width / 2.0; var cy = height / 2.0;
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var dx = x - cx; var dy = y - cy; var radius = (int)Math.Sqrt(dx * dx + dy * dy);
                image.SetPixel(x, y, radius / ring % 2 == 0 ? a : b);
            }
        return image;
    }

    private static ColorImage StripesV(int width, int height, int period)
    {
        var image = new ColorImage(width, height); var a = new Color(210, 210, 40); var b = new Color(40, 40, 40);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, (x / period % 2 == 0) ? a : b);
        return image;
    }

    private static ColorImage Keyed(int width, int height, Color key)
    {
        var image = new ColorImage(width, height);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, key);
        for (var y = height / 4; y < 3 * height / 4; y++)
            for (var x = width / 4; x < 3 * width / 4; x++)
                image.SetPixel(x, y, ((x + y) % 2 == 0) ? new(200, 120, 40) : new(40, 120, 200));
        return image;
    }

    private static ColorImage ThinLines(int width, int height, int spacing)
    {
        var image = new ColorImage(width, height);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                image.SetPixel(x, y, x % spacing == 0 || y % spacing == 0 ? new(230, 230, 230) : new(20, 20, 20));
        return image;
    }

    private static string Snapshot(string name, ClustersView view)
    {
        var output = new StringBuilder();
        output.Append("case ").Append(name).Append('\n');
        output.Append("size ").Append(view.Width).Append('x').Append(view.Height).Append('\n');
        output.Append("output_len ").Append(view.Output.Count).Append('\n');
        output.Append("cluster_indices ").Append(string.Join(',', view.ClusterIndices.Select(static index => index.Value))).Append('\n');
        output.Append("raster_rgba ").Append(Convert.ToHexString(view.ToColorImage().Pixels.ToArray()).ToLowerInvariant()).Append('\n');
        output.Append("clusters:\n");
        var ordinal = 0;
        foreach (var cluster in view)
        {
            var color = cluster.Color; var residue = cluster.ResidueColor; var rect = cluster.Rect;
            output.Append("  ").Append(ordinal++).Append(": area=").Append(cluster.Area)
                .Append(" color=").Append(color.R).Append(',').Append(color.G).Append(',').Append(color.B).Append(',').Append(color.A)
                .Append(" residue=").Append(residue.R).Append(',').Append(residue.G).Append(',').Append(residue.B).Append(',').Append(residue.A)
                .Append(" rect=").Append(rect.Left).Append(',').Append(rect.Top).Append(',').Append(rect.Right).Append(',').Append(rect.Bottom)
                .Append(" depth=").Append(cluster.Depth.ToString(CultureInfo.InvariantCulture))
                .Append(" holes=").Append(cluster.Holes.Count)
                .Append(" num_holes=").Append(cluster.NumHoles.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }
        return output.ToString();
    }
}
