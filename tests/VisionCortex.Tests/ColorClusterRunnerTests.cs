using System.Buffers.Binary;
using VisionCortex;
using VisionCortex.ColorClusters;
using Xunit;

namespace VisionCortex.Tests;

public sealed partial class ColorClusterRunnerTests
{
    [Fact]
    public void PublicColorClusteringConstantsMatchThePinnedModuleValues()
    {
        Assert.Equal(uint.MaxValue, ColorClusterConstants.HierarchicalMax);
        Assert.Equal(new ClusterIndex(0), ColorClusterConstants.Zero);
        Assert.Equal(ColorClusterConstants.HierarchicalMax, new RunnerConfig().Hierarchical);
    }

    private static ColorImage Solid(int width, int height, Color color)
    {
        var image = new ColorImage(width, height);
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, color);
        return image;
    }

    [Fact]
    public void SolidFixtureMatchesPinnedRustFullClusterAndRasterSnapshot()
    {
        // Expected hashes and aggregate are from tests/parity/solid.snap at
        // VisionCortex 0062088c89645aac76c00e066deb7e8f53980dd7.
        var result = new Runner(new RunnerConfig(), Solid(40, 40, new(90, 140, 190))).Run();
        var view = result.View();
        Assert.Equal((nuint)1, result.OutputLength);
        Assert.True(view.Output.Count == 1, string.Join(",", view.Output.Select(static index => index.Value)));
        Assert.Equal(new ClusterIndex(2), view.Output[0]);
        Assert.Equal(1600, view.ClusterIndices.Count);
        Assert.All(view.ClusterIndices, index => Assert.Equal(new ClusterIndex(2), index));

        var cluster = Assert.Single(view);
        Assert.Equal((nuint)1600, cluster.Area);
        Assert.Equal(new Color(90, 140, 190), cluster.Color);
        Assert.Equal(new Color(90, 140, 190), cluster.ResidueColor);
        Assert.Equal(new BoundingRect(0, 0, 40, 40), cluster.Rect);
        Assert.Equal(0u, cluster.Depth);
        Assert.Empty(cluster.Holes);
        Assert.Equal(0u, cluster.NumHoles);

        Assert.Equal("38600ac0c31e1b25", HashIndices(view.ClusterIndices));
        Assert.Equal(cluster.ToImage(view).ToString(), cluster.ToShape(view).Image.ToString());
        var raster = view.ToColorImage();
        Assert.Equal("5fb9810cfeb46e25", HashBytes(raster.Pixels));
        Assert.All(Enumerable.Range(0, 1600), i => Assert.Equal(new Color(90, 140, 190), raster.GetPixelAt(i)));
    }

    [Fact]
    public void ColorClusterCompoundPathsMatchPinnedHoleModesAndSimplifiers()
    {
        static string Bits(double value) => unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16");
        static void Emit(string name, CompoundPath path, List<string> lines)
        {
            lines.Add($"[{name}] paths={path.Paths.Count}");
            for (var index = 0; index < path.Paths.Count; index++)
            {
                var element = path.Paths[index];
                switch (element)
                {
                    case CompoundPathElement.IntegerPath integer:
                        lines.Add($"path={index} i32" + string.Concat(integer.Value.Path.Select(static p => $" {p.X},{p.Y}")));
                        break;
                    case CompoundPathElement.FloatPath floating:
                        lines.Add($"path={index} f64" + string.Concat(floating.Value.Path.Select(p => $" {Bits(p.X)},{Bits(p.Y)}")));
                        break;
                    case CompoundPathElement.SplinePath spline:
                        lines.Add($"path={index} spline" + string.Concat(spline.Value.Points.Select(p => $" {Bits(p.X)},{Bits(p.Y)}")));
                        break;
                }
            }
        }

        var color = new Color(50, 80, 120);
        var parentImage = Solid(10, 10, color);
        var view = new Runner(new RunnerConfig(), parentImage).Run().View();
        var cluster = new ColorCluster();
        for (var y = 1; y < 7; y++)
        for (var x = 1; x < 8; x++) cluster.Add((uint)(y * 10 + x), color, x, y);
        for (var y = 2; y < 6; y++)
        for (var x = 2; x < 7; x++) cluster.Holes.Add((uint)(y * 10 + x));

        var lines = new List<string>();
        foreach (var (hole, holeName) in new[] { (true, "with-hole"), (false, "filled") })
        {
            Emit($"{holeName}-none", cluster.ToCompoundPath(view, hole, PathSimplifyMode.None, 0, 0, 0, 0), lines);
            Emit($"{holeName}-polygon", cluster.ToCompoundPath(view, hole, PathSimplifyMode.Polygon, 0, 0, 0, 0), lines);
            Emit($"{holeName}-spline", cluster.ToCompoundPath(view, hole, PathSimplifyMode.Spline, Math.PI / 4, 2, 10, Math.PI / 4), lines);
        }

        var multiView = new Runner(new RunnerConfig(), Solid(20, 12, color)).Run().View();
        var multi = new ColorCluster();
        for (var y = 1; y <= 6; y++)
        for (var x = 1; x <= 6; x++)
            if (x == 1 || x == 6 || y == 1 || y == 6) multi.Add((uint)(y * 20 + x), color, x, y);
        for (var y = 2; y <= 5; y++)
        for (var x = 2; x <= 5; x++) multi.Holes.Add((uint)(y * 20 + x));
        for (var y = 2; y <= 4; y++)
        for (var x = 10; x <= 12; x++) multi.Add((uint)(y * 20 + x), color, x, y);
        multi.Add((uint)(9 * 20 + 17), color, 17, 9);
        foreach (var (hole, holeName) in new[] { (true, "multi-with-hole"), (false, "multi-filled") })
        {
            Emit($"{holeName}-none", multi.ToCompoundPath(multiView, hole, PathSimplifyMode.None, 0, 0, 0, 0), lines);
            Emit($"{holeName}-polygon", multi.ToCompoundPath(multiView, hole, PathSimplifyMode.Polygon, 0, 0, 0, 0), lines);
            Emit($"{holeName}-spline", multi.ToCompoundPath(multiView, hole, PathSimplifyMode.Spline, Math.PI / 4, 2, 10, Math.PI / 4), lines);
        }

        var runnerImage = new ColorImage(16, 12);
        var background = new Color(20, 20, 20);
        var red = new Color(240, 40, 40);
        var blue = new Color(40, 80, 240);
        var yellow = new Color(240, 220, 40);
        for (var y = 0; y < 12; y++)
        for (var x = 0; x < 16; x++)
        {
            var runnerPixelColor = ((x == 1 || x == 6) && y is >= 1 and <= 6)
                || ((y == 1 || y == 6) && x is >= 1 and <= 6) ? red
                : x is >= 8 and <= 10 && y is >= 2 and <= 4 ? blue
                : x == 13 && y == 9 ? yellow
                : background;
            runnerImage.SetPixel(x, y, runnerPixelColor);
        }
        var runnerView = new Runner(new RunnerConfig(), runnerImage).Run().View();
        for (var index = 0; index < runnerView.Count; index++)
        {
            var runnerCluster = runnerView.ElementAt(index);
            Emit($"runner-{index}-none", runnerCluster.ToCompoundPath(runnerView, true, PathSimplifyMode.None, 0, 0, 0, 0), lines);
            Emit($"runner-{index}-polygon", runnerCluster.ToCompoundPath(runnerView, true, PathSimplifyMode.Polygon, 0, 0, 0, 0), lines);
            Emit($"runner-{index}-spline", runnerCluster.ToCompoundPath(runnerView, true, PathSimplifyMode.Spline, Math.PI / 4, 2, 10, Math.PI / 4), lines);
        }
        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ColorClusters", "compound-path.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void IncrementalAndBlockingRunnersReturnIdenticalCompleteSolidOutput()
    {
        var input = Solid(17, 9, new(17, 51, 204, 128));
        var blocking = new Runner(new RunnerConfig { BatchSize = 7 }, input).Run();
        var incremental = new Runner(new RunnerConfig { BatchSize = 7 }, input).Start();
        var ticks = 0;
        while (!incremental.Tick())
        {
            Assert.InRange(incremental.Progress, 0u, 100u);
            ticks++;
        }
        Assert.True(ticks > 1);
        var stepped = incremental.Result();
        Assert.Equal(blocking.View().ClusterIndices, stepped.View().ClusterIndices);
        Assert.Equal(blocking.View().Output, stepped.View().Output);
        Assert.Equal(blocking.View().ToColorImage().Pixels, stepped.View().ToColorImage().Pixels);
        Assert.Throws<InvalidOperationException>(() => incremental.Tick());
    }

    [Fact]
    public void Negative_runner_batch_size_wraps_like_the_pinned_i32_to_u32_cast()
    {
        var input = Solid(2, 2, new(17, 51, 204, 128));
        var result = new Runner(new RunnerConfig { BatchSize = -1 }, input).Run();
        var view = result.View();
        var actual = string.Join('\n', new[]
        {
            $"dimensions={view.Width}x{view.Height}",
            $"output={string.Join(',', view.Output.Select(static index => index.Value))}",
            $"indices={string.Join(',', view.ClusterIndices.Select(static index => index.Value))}",
            $"rgba={string.Join(',', view.ToColorImage().Pixels)}"
        }) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ColorClusters", "negative-batch-size.snap"));
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Native_usize_runner_configuration_and_cluster_area_match_pinned_output()
    {
        var image = new ColorImage(4, 2);
        Color[] colors = [new(220, 30, 30, 255), new(30, 220, 30, 255), new(30, 30, 220, 255), new(220, 220, 30, 255)];
        for (var y = 0; y < 2; y++)
            for (var x = 0; x < 4; x++) image.SetPixel(x, y, colors[(x + y * 2) % colors.Length]);

        var config = new RunnerConfig
        {
            GoodMinArea = nuint.MaxValue - (nuint.MaxValue >> 2),
            GoodMaxArea = nuint.MaxValue,
            HollowNeighbours = nuint.MaxValue
        };
        var view = new Runner(config, image).Run().View();
        var actual = string.Join('\n', new[]
        {
            $"config|good-min={config.GoodMinArea}|good-max={config.GoodMaxArea}|hollow-neighbours={config.HollowNeighbours}",
            $"dimensions={view.Width}x{view.Height}",
            $"output-length={view.Output.Count}",
            $"output={string.Join(',', view.Output.Select(static index => index.Value))}",
            $"areas={string.Join(',', view.Select(static cluster => cluster.Area))}",
            $"indices={string.Join(',', view.ClusterIndices.Select(static index => index.Value))}",
            $"rgba={string.Join(',', view.ToColorImage().Pixels)}"
        }) + "\n";
#if DEBUG
        const string profile = "debug";
#else
        const string profile = "release";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ColorClusters", $"usize-config-{profile}.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Color_same_shift_edges_and_runner_configuration_guard_follow_rust_build_profile()
    {
        var red = new Color(255, 0, 0);
        var cyan = new Color(0, 255, 255);
#if DEBUG
        Assert.Throws<ArgumentOutOfRangeException>(() => Runner.ColorSame(red, cyan, -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Runner.ColorSame(red, cyan, 8, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Runner.ColorSame(red, cyan, 32, 0));
#else
        Assert.False(Runner.ColorSame(red, cyan, -1, 0));
        Assert.False(Runner.ColorSame(red, cyan, 8, 0));
        Assert.False(Runner.ColorSame(red, cyan, 32, 0));
#endif
        var runner = new Runner(new RunnerConfig { IsSameColorA = 8 }, new ColorImage());
        Assert.Throws<InvalidOperationException>(() => runner.Builder());
    }

    [Fact]
    public void Color_cluster_runner_preserves_empty_image_dimensions_and_empty_outputs()
    {
        foreach (var (width, height) in new[] { (0, 0), (0, 4), (4, 0) })
        {
            var view = new Runner(new RunnerConfig(), new ColorImage(width, height)).Run().View();
            Assert.Equal((uint)width, view.Width);
            Assert.Equal((uint)height, view.Height);
            Assert.Empty(view.Output);
            Assert.Empty(view.ClusterIndices);
            Assert.Empty(view.Pixels);
        }

        var nativeCases = new (string Name,nuint Width,nuint Height)[]
        {
            ("max-width",nuint.MaxValue,0),
            ("max-height",0,nuint.MaxValue),
            ("cast-wrap-width",(nuint)1<<32,0),
        };
        var lines = new List<string>();
        foreach (var (name,width,height) in nativeCases)
        {
            var result = new Runner(new RunnerConfig(),new ColorImage(width,height)).Run();
            var view = result.View();
            var rendered = view.ToColorImage();
            var taken = result.TakeImage();
            lines.Add($"empty-native|{name}|view={view.Width}x{view.Height};output={view.Output.Count};indices={view.ClusterIndices.Count};pixels={view.Pixels.Count};view-image={rendered.WidthUSize}x{rendered.HeightUSize};take-image={taken.WidthUSize}x{taken.HeightUSize}");
        }
        var actual = string.Join('\n',lines) + "\n" + string.Join('\n',lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","ColorClusters","native-empty-dimensions.snap")).Replace("\r\n","\n");
        Assert.Equal(fixture,actual);
    }

    [Fact]
    public void RunnerCallbacksAndColorPredicatesAreAppliedToComponentAndHierarchyStages()
    {
        var image = new ColorImage(3, 1);
        image.SetPixel(0, 0, new(0, 0, 0));
        image.SetPixel(1, 0, new(10, 0, 0));
        image.SetPixel(2, 0, new(255, 255, 255));
        var sameCalls = 0;
        var diffCalls = 0;
        var deepenCalls = 0;
        var hollowCalls = 0;
        var clusters = new Builder().From(image).Diagonal(false).Hierarchical(uint.MaxValue)
            .BatchSize(3).Key(default).KeyingAction(KeyingAction.Keep)
            .Same((a, b) => { sameCalls++; return a.R / 10 == b.R / 10 && a.G == b.G && a.B == b.B; })
            .Diff((a, b) => { diffCalls++; return Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B); })
            .Deepen((_, _, _) => { deepenCalls++; return false; })
            .Hollow((_, _, _) => { hollowCalls++; return false; })
            .Run();

        Assert.True(sameCalls > 0);
        Assert.True(diffCalls > 0);
        Assert.True(deepenCalls > 0);
        Assert.True(hollowCalls > 0);
        Assert.Single(clusters.View().Output);
    }

    private static string HashIndices(IReadOnlyList<ClusterIndex> indices)
    {
        var bytes = new byte[indices.Count * sizeof(uint)];
        for (var i = 0; i < indices.Count; i++) BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4), indices[i].Value);
        return HashBytes(bytes);
    }

    private static string HashBytes(IEnumerable<byte> bytes)
    {
        const ulong offset = 0xcbf29ce484222325;
        const ulong prime = 0x100000001b3;
        var hash = offset;
        foreach (var value in bytes) hash = unchecked((hash ^ value) * prime);
        return hash.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
    }
}
