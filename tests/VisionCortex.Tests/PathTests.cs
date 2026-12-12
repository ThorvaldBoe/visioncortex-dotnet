using Xunit;

namespace VisionCortex.Tests;

public sealed class PathTests
{
    [Fact]
    public void Boundary_is_row_major_and_reports_first_point_and_length()
    {
        var image = BinaryImage.FromString("***\n***\n***\n");
        var (boundary, first, length) = Shape.ImageBoundaryAndPositionLength(image);
        Assert.Equal(new PointI32(0, 0), first);
        Assert.Equal(8u, length);
        Assert.Equal("***\n*-*\n***\n", boundary.ToString());
        Assert.Equal(new[] { new PointI32(0,0), new(1,0), new(2,0), new(0,1), new(2,1), new(0,2), new(1,2), new(2,2) }, Shape.ImageBoundaryList(image));
    }

    [Fact]
    public void Empty_and_single_pixel_paths_have_upstream_open_closed_semantics()
    {
        Assert.Empty(PathI32.ImageToPath(new BinaryImage(0, 0), true).Path);
        var image = BinaryImage.FromString("*\n");
        var path = PathI32.ImageToPath(image, true);
        Assert.Equal(new[] { new PointI32(0,0), new(1,0), new(1,1), new(0,1), new(0,0) }, path.Path);
        Assert.Equal(path.Path, path.ToClosed().Path);
        Assert.Equal(path.Path[..^1], path.ToOpen().Path);
        Assert.Equal("M0,0 L1,0 L1,1 Z ", new PathI32([new(0,0),new(1,0),new(1,1),new(0,0)]).ToSvgString(true));
    }

    [Fact]
    public void Path_offset_and_float_conversion_preserve_point_order()
    {
        var path = new PathI32([new(2,3), new(-1,4)]);
        path.Offset(new(5,-2));
        Assert.Equal(new[] { new PointI32(7,1), new(4,2) }, path.Path);
        Assert.Equal(new[] { new PointF64(7,1), new(4,2) }, path.ToPathF64().Path);
    }
}
