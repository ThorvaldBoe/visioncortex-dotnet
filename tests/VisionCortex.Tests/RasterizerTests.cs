using Xunit;

namespace VisionCortex.Tests;

public sealed class RasterizerTests
{
    [Fact]
    public void Public_rasterizer_iterator_types_expose_single_pass_next_and_exhaustion()
    {
        var line=Rasterizers.Bresenham(new(0,0),new(2,1));
        Assert.IsType<BresenhamIterator>(line);
        Assert.Equal(new PointI32(0,0),line.Next());
        Assert.Equal(new PointI32(1,1),line.Next());
        Assert.Equal(new PointI32(2,1),line.Next());
        Assert.Null(line.Next());
        Assert.Null(line.Next());

        var triangle=Rasterizers.WalkTriangle(new(0,0),new(2,2),new(2,0));
        Assert.IsType<TriangleRasterizer>(triangle);
        Assert.Equal(new PointI32(0,0),triangle.Next());
        Assert.Equal(new PointI32(1,0),triangle.Next());
        Assert.Equal(new PointI32(2,0),triangle.Next());
        Assert.Equal(new PointI32(1,1),triangle.Next());
        Assert.Equal(new PointI32(2,1),triangle.Next());
        Assert.Equal(new PointI32(2,2),triangle.Next());
        Assert.Null(triangle.Next());
    }

    [Fact]
    public void Triangle_scan_conversion_matches_pinned_ordered_point_list()
    {
        var actual=Rasterizers.WalkTriangle(new(0,0),new(4,4),new(4,0)).ToArray();
        var expected=new[]{new PointI32(0,0),new(1,0),new(2,0),new(3,0),new(4,0),new(1,1),new(2,1),new(3,1),new(4,1),new(2,2),new(3,2),new(4,2),new(3,3),new(4,3),new(4,4)};
        Assert.Equal(expected,actual);
        var image=new BinaryImage(5,5);Rasterizers.RasterizeTriangle(new(0,0),new(4,4),new(4,0),image);
        Assert.Equal("*****\n-****\n--***\n---**\n----*\n",image.ToString());
    }

    [Fact]
    public void Complete_line_and_triangle_iterator_outputs_match_pinned_rust_profiles()
    {
        var actual = string.Join("\n", new[]
        {
            Line("horizontal", new(0,0), new(4,0)),
            Line("vertical", new(2,-2), new(2,2)),
            Line("diagonal", new(0,0), new(4,4)),
            Line("shallow-reverse", new(4,1), new(0,0)),
            Line("steep-reverse", new(1,4), new(0,0)),
            Line("point", new(3,-2), new(3,-2)),
            Triangle("right", new(0,0), new(4,4), new(4,0)),
            Triangle("scalene", new(1,1), new(8,4), new(4,8)),
            Triangle("flat", new(0,2), new(2,2), new(4,2)),
            Triangle("repeated", new(1,1), new(1,1), new(3,3)),
        }) + "\n";

        foreach (var fixtureName in new[] { "full-output-debug.snap", "full-output-release.snap" })
        {
            var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Rasterizer", fixtureName)).Replace("\r\n", "\n");
            Assert.Equal(expected, actual);
        }
    }

    private static string Line(string name, PointI32 from, PointI32 to)
    {
        try
        {
            var points = string.Join(';', Rasterizers.Bresenham(from, to).Select(p => $"{p.X},{p.Y}"));
            return $"line:{name}=ok:{points}";
        }
        catch (Exception)
        {
            return $"line:{name}=panic";
        }
    }

    private static string Triangle(string name, PointI32 a, PointI32 b, PointI32 c)
    {
        try
        {
            var points = string.Join(';', Rasterizers.WalkTriangle(a, b, c).Select(p => $"{p.X},{p.Y}"));
            return $"triangle:{name}=ok:{points}";
        }
        catch (Exception)
        {
            return $"triangle:{name}=panic";
        }
    }

    [Fact]
    public void Second_pinned_triangle_fixture_matches_every_scanned_pixel()
    {
        var expected = new[]
        {
            new PointI32(1,1), new(2,1),
            new(1,2), new(2,2), new(3,2), new(4,2),
            new(2,3), new(3,3), new(4,3), new(5,3), new(6,3),
            new(2,4), new(3,4), new(4,4), new(5,4), new(6,4), new(7,4), new(8,4),
            new(3,5), new(4,5), new(5,5), new(6,5), new(7,5),
            new(3,6), new(4,6), new(5,6), new(6,6),
            new(4,7), new(5,7), new(4,8),
        };
        Assert.Equal(expected, Rasterizers.WalkTriangle(new(1,1), new(8,4), new(4,8)));
    }

    [Fact]
    public void Rasterized_triangle_outputs_match_both_remaining_pinned_masks()
    {
        var image = new BinaryImage(5, 5);
        Rasterizers.RasterizeTriangle(new(0,0), new(0,4), new(4,4), image);
        Assert.Equal("*----\n**---\n***--\n****-\n*****\n", image.ToString());

        image = new BinaryImage(6, 11);
        Rasterizers.RasterizeTriangle(new(0,0), new(5,5), new(0,10), image);
        Assert.Equal("*-----\n**----\n***---\n****--\n*****-\n******\n*****-\n****--\n***---\n**----\n*-----\n", image.ToString());
    }

    [Fact]
    public void Bresenham_i32_minimum_delta_matches_pinned_debug_and_release_outputs()
    {
        string actual;
        IEnumerable<PointI32> points;
        try
        {
            points = Rasterizers.Bresenham(new(int.MinValue, 0), new(0, 0));
            actual = "construct=ok\n";
        }
        catch (OverflowException) { actual = "construct=panic\nresult=panic\n"; points = []; }
        if (!actual.StartsWith("construct=panic", StringComparison.Ordinal))
        {
            try { actual += "result=ok:" + string.Join(';', points.Select(point => $"{point.X},{point.Y}")) + "\n"; }
            catch (OverflowException) { actual += "result=panic\n"; }
        }
#if DEBUG
        const string fixtureName = "bresenham-overflow-debug.snap";
#else
        const string fixtureName = "bresenham-overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Rasterizer", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Isosceles_triangle_classifier_matches_pinned_positive_and_negative_shapes()
    {
        Assert.False(Shape.From(BinaryImage.FromString("***\n***\n***\n")).IsIsoscelesTriangle());
        Assert.True(Shape.From(BinaryImage.FromString("-*-\n***\n***\n")).IsIsoscelesTriangle());
        Assert.True(Shape.From(BinaryImage.FromString("--*--\n-***-\n-***-\n*****\n")).IsIsoscelesTriangle());
        Assert.False(Shape.From(BinaryImage.FromString("-***-\n-***-\n*****\n*****\n")).IsIsoscelesTriangle());
    }

    [Fact]
    public void Quadrilateral_classifier_matches_pinned_polygon_and_round_shapes()
    {
        Assert.False(Shape.From(BinaryImage.FromString("--***--\n-*****-\n*******\n*******\n*******\n-*****-\n--***--\n")).IsQuadrilateral());
        Assert.True(Shape.From(BinaryImage.FromString("----*----\n---***---\n--*****--\n-*******-\n*********\n*********\n*********\n-*******-\n--*****--\n---***---\n----*----\n")).IsQuadrilateral());
        Assert.False(Shape.From(BinaryImage.FromString("----*----\n--*****--\n-*******-\n-*******-\n*********\n*********\n*********\n-*******-\n-*******-\n--*****--\n----*----\n")).IsQuadrilateral());
    }
}
