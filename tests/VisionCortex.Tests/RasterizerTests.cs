using Xunit;

namespace VisionCortex.Tests;

public sealed class RasterizerTests
{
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
