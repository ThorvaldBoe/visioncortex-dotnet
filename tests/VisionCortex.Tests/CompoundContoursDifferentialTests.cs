using Xunit;

namespace VisionCortex.Tests;

public sealed class CompoundContoursDifferentialTests
{
    [Fact]
    public void Compound_contour_paths_match_pinned_outputs_for_openings_diagonals_and_corner_holes()
    {
        static ulong Bits(double value)
        {
            var bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(value));
            return (bits & 0x7ff0000000000000UL) == 0x7ff0000000000000UL && (bits & 0x000fffffffffffffUL) != 0
                ? 0x7ff8000000000000UL
                : bits;
        }

        static void Emit(string name, CompoundPath compound, List<string> output)
        {
            output.Add($"[{name}] paths={compound.Paths.Count}");
            for (var index = 0; index < compound.Paths.Count; index++)
            {
                switch (compound.Paths[index])
                {
                    case CompoundPathElement.IntegerPath integer:
                        output.Add($"path={index} i32" + string.Concat(integer.Value.Path.Select(p => $" {p.X},{p.Y}")));
                        break;
                    case CompoundPathElement.FloatPath floating:
                        output.Add($"path={index} f64" + string.Concat(floating.Value.Path.Select(p => $" {Bits(p.X):x16},{Bits(p.Y):x16}")));
                        break;
                    case CompoundPathElement.SplinePath spline:
                        output.Add($"path={index} spline" + string.Concat(spline.Value.Points.Select(p => $" {Bits(p.X):x16},{Bits(p.Y):x16}")));
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown compound path element {compound.Paths[index].GetType().Name}");
                }
            }
        }

        static void EmitDiagonalCase(string name, BinaryImage image, bool diagonal, List<string> output)
        {
            var clusters = image.ToClusters(diagonal).Items;
            output.Add($"[{name}] clusters={clusters.Count}");
            for (var index = 0; index < clusters.Count; index++)
            {
                var cluster = clusters[index];
                var rect = cluster.Rect;
                output.Add($"cluster={index} size={cluster.Size} rect={rect.Left},{rect.Top},{rect.Right},{rect.Bottom}");
                try
                {
                    Emit($"{name}-{index}", cluster.ToCompoundPath(PathSimplifyMode.None, 0, 0, 0, 0), output);
                }
                catch (Exception)
                {
                    output.Add($"[{name}-{index}] contour=panic");
                }
            }
        }

        var output = new List<string>();
        var image = new BinaryImage(15, 12);
        for (var y = 2; y < 9; y++)
        for (var x = 3; x < 12; x++)
            if (x == 3 || x == 11 || y == 2 || y == 8) image.SetPixel(x, y, true);
        var cluster = Assert.Single(image.ToClusters(false).Items);
        Assert.Equal(3, cluster.Rect.Left);
        Assert.Equal(2, cluster.Rect.Top);
        Emit("none", cluster.ToCompoundPath(PathSimplifyMode.None, 0, 0, 0, 0), output);
        Emit("polygon", cluster.ToCompoundPath(PathSimplifyMode.Polygon, 0, 0, 0, 0), output);
        Emit("spline", cluster.ToCompoundPath(PathSimplifyMode.Spline, Math.PI / 4, 2, 10, Math.PI / 4), output);

        var notch = new BinaryImage(9, 9);
        for (var x = 1; x < 8; x++)
        {
            notch.SetPixel(x, 1, x != 4);
            notch.SetPixel(x, 7, true);
        }
        for (var y = 1; y < 8; y++)
        {
            notch.SetPixel(1, y, true);
            notch.SetPixel(7, y, true);
        }
        var offset = new PointI32(-3, 5);
        Emit("notch-none", Cluster.ImageToCompoundPath(offset, notch, PathSimplifyMode.None, 0, 0, 0, 0), output);
        Emit("notch-polygon", Cluster.ImageToCompoundPath(offset, notch, PathSimplifyMode.Polygon, 0, 0, 0, 0), output);

        var diagonalImage = BinaryImage.FromString("*-\n-*");
        EmitDiagonalCase("diagonal-four", diagonalImage, false, output);
        EmitDiagonalCase("diagonal-eight", diagonalImage, true, output);
        var checkerboard = BinaryImage.FromString("*-*\n-*-\n*-*");
        EmitDiagonalCase("checkerboard-four", checkerboard, false, output);
        EmitDiagonalCase("checkerboard-eight", checkerboard, true, output);

        var cornerTouch = new BinaryImage(7, 7);
        for (var y = 1; y < 6; y++)
        for (var x = 1; x < 6; x++)
            if (!(x >= 2 && x < 5) || !(y >= 2 && y < 5)) cornerTouch.SetPixel(x, y, true);
        cornerTouch.SetPixel(1, 1, false);
        var cornerCluster = Assert.Single(cornerTouch.ToClusters(false).Items);
        Emit("corner-touch-none", cornerCluster.ToCompoundPath(PathSimplifyMode.None, 0, 0, 0, 0), output);
        Emit("corner-touch-polygon", cornerCluster.ToCompoundPath(PathSimplifyMode.Polygon, 0, 0, 0, 0), output);

        var actual = string.Join('\n', output) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "compound-contours.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
