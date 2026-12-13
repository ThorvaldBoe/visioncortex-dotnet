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

        foreach (var (name, image) in new[]
        {
            ("empty", new BinaryImage(0, 0)),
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

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeGeometry", "full-output.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
