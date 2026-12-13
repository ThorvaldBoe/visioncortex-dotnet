using Xunit;

namespace VisionCortex.Tests;

public sealed class ShapeGeometryParityTests
{
    [Fact]
    public void Shape_generation_classification_and_boundary_order_match_pinned_full_outputs()
    {
        static string Mask(BinaryImage image) => image.ToString().Replace("\r", "").Replace('\n', '/').TrimEnd('/');
        static string Point(PointI32? point) => point is { } p ? $"{p.X},{p.Y}" : "none";
        static string Points(IEnumerable<PointI32> points) => string.Join(';', points.Select(static p => $"{p.X},{p.Y}"));
        static string Capture(Func<bool> action)
        {
            try { return action().ToString().ToLowerInvariant(); }
            catch { return "panic"; }
        }
        static string CaptureDimensions(Func<Shape> action)
        {
            try
            {
                var shape = action();
                return $"{shape.Image.WidthUSize}x{shape.Image.HeightUSize}";
            }
            catch { return "panic"; }
        }
        static void AddMask(List<string> lines, string name, Shape shape) => lines.Add($"mask|{name}|{Mask(shape.Image)}");
        static void AddClassification(List<string> lines, string name, Shape shape) => lines.Add(
            $"classify|{name}|{shape.IsCircle().ToString().ToLowerInvariant()}|{shape.IsEllipse().ToString().ToLowerInvariant()}|{shape.IsQuadrilateral().ToString().ToLowerInvariant()}|{shape.IsIsoscelesTriangle().ToString().ToLowerInvariant()}");

        var lines = new List<string>();
        AddMask(lines, "circle-3", Shape.Circle(3, 3));
        AddMask(lines, "circle-5", Shape.Circle(5, 5));
        AddMask(lines, "circle-7", Shape.Circle(7, 7));
        AddMask(lines, "circle-wide", Shape.Circle(9, 5));
        AddMask(lines, "ellipse-5", Shape.Ellipse(5, 5));
        AddMask(lines, "ellipse-wide", Shape.Ellipse(7, 5));
        AddMask(lines, "ellipse-tall", Shape.Ellipse(5, 7));
        AddMask(lines, "ellipse-empty-width", Shape.Ellipse(0, 3));
        AddMask(lines, "rounded-zero", Shape.RoundedRect(BoundingRect.NewXYWH(0, 0, 6, 4), 0));
        AddMask(lines, "rounded-clamped", Shape.RoundedRect(BoundingRect.NewXYWH(0, 0, 10, 10), 99));
        AddMask(lines, "rounded-rect", Shape.RoundedRect(BoundingRect.NewXYWH(0, 0, 11, 9), 4));

        foreach (var (name, shape) in new (string Name, Shape Shape)[]
        {
            ("circle-i32-max-plus-one-x-zero", Shape.Circle((nuint)int.MaxValue + 1, 0)),
            ("circle-zero-x-i32-max-plus-one", Shape.Circle(0, (nuint)int.MaxValue + 1)),
            ("ellipse-i32-max-plus-one-x-zero", Shape.Ellipse((nuint)int.MaxValue + 1, 0)),
            ("ellipse-zero-x-i32-max-plus-one", Shape.Ellipse(0, (nuint)int.MaxValue + 1))
        })
            lines.Add($"native-empty|{name}|{shape.Image.WidthUSize}x{shape.Image.HeightUSize}");
        lines.Add($"native-empty-outcome|ellipse-max-x-zero|{CaptureDimensions(() => Shape.Ellipse(nuint.MaxValue, 0))}");
        lines.Add($"native-empty-outcome|ellipse-zero-x-max|{CaptureDimensions(() => Shape.Ellipse(0, nuint.MaxValue))}");

        foreach (var (name, image) in new[]
        {
            ("empty", new BinaryImage(0, 0)),
            ("native-empty-wide", new BinaryImage(nuint.MaxValue, 0)),
            ("solid", BinaryImage.FromString("***\n***\n***\n")),
            ("asymmetric", BinaryImage.FromString("*--*\n**-*\n-***\n")),
        })
        {
            var (boundary, first, length) = Shape.ImageBoundaryAndPositionLength(image);
            lines.Add($"boundary|{name}|{Point(first)}|{length}|{Mask(boundary)}|{Points(Shape.ImageBoundaryList(image))}|{Points(Shape.ImageBoundaryListTranspose(image, true))}");
        }

        AddClassification(lines, "circle-5", Shape.Circle(5, 5));
        AddClassification(lines, "circle-7", Shape.Circle(7, 7));
        AddClassification(lines, "solid-3", Shape.From(BinaryImage.FromString("***\n***\n***\n")));
        AddClassification(lines, "quad", Shape.From(BinaryImage.FromString("----*----\n---***---\n--*****--\n-*******-\n*********\n*********\n*********\n-*******-\n--*****--\n---***---\n----*----\n")));
        AddClassification(lines, "triangle", Shape.From(BinaryImage.FromString("--*--\n-***-\n-***-\n*****\n")));

        foreach (var (name, width, height) in new[]
        {
            ("empty-0x0", 0, 0), ("empty-0x5", 0, 5), ("empty-5x0", 5, 0),
            ("thin-1x5", 1, 5), ("thin-5x1", 5, 1), ("small-4x5", 4, 5),
            ("small-5x4", 5, 4), ("rect-5x9", 5, 9), ("rect-9x5", 9, 5),
        })
        {
            var shape = Shape.From(new BinaryImage(width, height));
            lines.Add($"classify-edge|{name}|{Capture(shape.IsCircle)}|{Capture(shape.IsEllipse)}|{Capture(shape.IsQuadrilateral)}|{Capture(shape.IsIsoscelesTriangle)}");
        }

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "full-output.snap";
#else
        const string fixtureName = "full-output-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeGeometry", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
