using Xunit;

namespace VisionCortex.Tests;

public sealed class SplineTests
{
    [Fact]
    public void Spline_svg_format_matches_pinned_f64_precision_examples()
    {
        var spline=new Spline([new(2.22,2.67),new(3.5,3.48),new(4.19,4.72),new(5.68,5.26)]);
        Assert.Equal("M2.22 2.67 C3.5 3.48 4.19 4.72 5.68 5.26 ",spline.ToSvgString(false));
        Assert.Equal("M2.2 2.7 C3.5 3.5 4.2 4.7 5.7 5.3 ",spline.ToSvgString(false,precision:1));
        Assert.Equal("M2 3 C4 3 4 5 6 5 ",spline.ToSvgString(false,precision:0));
        Assert.Equal("M2.22 2.67 C3.5 3.48 4.19 4.72 5.68 5.26 Z ",spline.ToSvgString(true));
        var halfway=new Spline([new(2.5,3.5),new(0,0),new(0,0),new(0,0)]);
        Assert.Equal("M2 4 C0 0 0 0 0 0 ",halfway.ToSvgString(false,precision:0));
        Assert.Equal(1,spline.NumCurves);Assert.False(spline.IsEmpty);
        Assert.Throws<InvalidOperationException>(()=>new Spline(Enumerable.Range(0,5).Select(i=>new PointF64(i,0))).ToSvgString(false));
    }

    [Fact]
    public void Closed_path_spline_short_path_fallbacks_match_pinned_assembly_rules()
    {
        var oneVertex=Spline.FromPathF64(new PathF64([new(8,9),new(8,9)]),Math.PI/4);
        Assert.Equal([new PointF64(0,0)],oneVertex.Points);

        var twoVertices=Spline.FromPathF64(new PathF64([new(2,3),new(5,7),new(2,3)]),Math.PI/4);
        Assert.Equal([new PointF64(2,3),new PointF64(5,7),new PointF64(5,7),new PointF64(5,7)],twoVertices.Points);
        Assert.Equal("M2 3 C5 7 5 7 5 7 ",twoVertices.ToSvgString(false,precision:0));
    }

    [Fact]
    public void Flo_curves_031_sparse_fit_keeps_handles_near_data_and_pins_endpoints()
    {
        var points=new[]{new PointF64(147,165),new(149,168),new(150,329)};
        var curves=SubdivideSmooth.FitPointsWithBeziers(points,10);
        Assert.NotEmpty(curves);Assert.Equal(points[0],curves[0][0]);Assert.Equal(points[^1],curves[^1][3]);
        foreach(var curve in curves)foreach(var point in curve)
        {
            Assert.InRange(point.X,137,160);Assert.InRange(point.Y,155,339);
        }
    }

    [Fact]
    public void Flo_curves_031_duplicate_points_and_sharp_turns_keep_valid_curve_chains()
    {
        var duplicate=new[]{new PointF64(0,0),new(5,5),new(5,5),new(10,40)};
        var curves=SubdivideSmooth.FitPointsWithBeziers(duplicate,10);
        Assert.NotEmpty(curves);Assert.Equal(duplicate[0],curves[0][0]);Assert.Equal(duplicate[^1],curves[^1][3]);
        var v=new List<PointF64>();
        for(var i=0;i<=20;i++)v.Add(new(i*15,i*15));
        for(var i=1;i<=20;i++)v.Add(new(300+i*15,300-i*15));
        var fitted=SubdivideSmooth.FitPointsWithBeziers(v,10);
        Assert.True(fitted.Length>=2);
        Assert.Equal(v[0],fitted[0][0]);Assert.Equal(v[^1],fitted[^1][3]);
        for(var i=1;i<fitted.Length;i++)Assert.Equal(fitted[i-1][3],fitted[i][0]);
    }

    [Fact]
    public void Open_path_corner_splice_and_smoothing_pin_endpoints()
    {
        var points=new PathF64([new(0,0),new(2,0),new(2,2)]);
        var corners=SubdivideSmooth.FindCorners(points,Math.PI/2-.1,false);
        Assert.Equal(3,corners.Count);Assert.True(corners[0]&&corners[1]&&corners[2]);
        var straight=new PathF64([new(0,0),new(1,0),new(2,0)]);
        var splices=SubdivideSmooth.FindSplicePoints(straight,1,false);Assert.True(splices[0]&&splices[2]);
        var smooth=SubdivideSmooth.SubdivideKeepCorners(points,corners,8,1,false).Path;
        Assert.Equal(points[0],smooth[0]);Assert.Equal(points[^1],smooth[^1]);
    }

    [Fact]
    public void Closed_spline_from_path_has_structural_curve_count_and_compound_svg_support()
    {
        var path=new PathF64([new(147,165),new(149,168),new(150,329),new(147,329),new(147,165)]);
        var spline=Spline.FromPathF64(path,Math.PI/4);
        Assert.False(spline.IsEmpty);Assert.Equal(0,(spline.Length-1)%3);
        foreach(var p in spline.Points){Assert.InRange(p.X,137,160);Assert.InRange(p.Y,155,339);}
        var compound=new CompoundPath();compound.AddSpline(new Spline([new(1,1),new(2,1),new(2,2),new(3,3)]));
        var (svg,offset)=compound.ToSvgString(false);
        Assert.Equal("M0 0 C1 0 1 1 2 2 ",svg);Assert.Equal(new PointF64(1,1),offset);
    }

    [Fact]
    public void Cluster_spline_contours_preserve_outer_hole_order_and_offset()
    {
        var image=BinaryImage.FromString("*******\n*-----*\n*-----*\n*-----*\n*-----*\n*-----*\n*******\n");
        var cluster=Assert.Single(image.ToClusters().Items);
        var compound=cluster.ToCompoundPath(PathSimplifyMode.Spline,Math.PI/4,2,10,Math.PI/4);
        Assert.Equal(2,compound.Paths.Count);
        Assert.All(compound.Paths,p=>Assert.IsType<CompoundPathElement.SplinePath>(p));
        var splines=compound.Paths.Cast<CompoundPathElement.SplinePath>().Select(p=>p.Value).ToArray();
        Assert.All(splines,s=>Assert.False(s.IsEmpty));
        Assert.Contains(splines[0].Points,p=>p.X<1.0||p.X>6.0);
        Assert.All(splines[1].Points,p=>Assert.InRange(p.X,1,6));
        Assert.All(splines[1].Points,p=>Assert.InRange(p.Y,1,6));
    }
}
