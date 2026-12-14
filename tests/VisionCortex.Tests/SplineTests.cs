using Xunit;

namespace VisionCortex.Tests;

public sealed class SplineTests
{
    [Fact]
    public void NativeSizedSmoothingIterationCountsMatchTheIntConvenienceOverload()
    {
        var points = new[] { new PointI32(0, 0), new PointI32(5, 0), new PointI32(5, 5), new PointI32(0, 5), new PointI32(0, 0) };
        var path = new PathI32(points);
        Assert.Equal((nuint)points.Length, path.LengthUSize);
        Assert.Equal((nuint)points.Length, new Path<int>([1, 2, 3, 4, 5]).LengthUSize);
        Assert.Equal(path.Smooth(0.7, 8, 2, 2).Path, path.Smooth(0.7, 8, 2, (nuint)2).Path);
        var floating = new PathF64(points.Select(point => new PointF64(point.X, point.Y)));
        Assert.Equal((nuint)points.Length, floating.LengthUSize);
        Assert.Equal(floating.Smooth(0.7, 8, 2, 2).Path, floating.Smooth(0.7, 8, 2, (nuint)2).Path);
        var spline = new Spline(new PointF64(0, 0));
        spline.Add(new(1, 0), new(2, 0), new(3, 0));
        Assert.Equal((nuint)4, spline.LengthUSize);
        Assert.Equal((nuint)1, spline.NumCurvesUSize);

        var image = new BinaryImage(5, 5);
        for (var y = 1; y < 4; y++)
            for (var x = 1; x < 4; x++) image.SetPixel(x, y, true);
        var intSplines = Cluster.ImageToSplines(image, Math.PI / 4, 2, 2, Math.PI / 4);
        var nativeSplines = Cluster.ImageToSplines(image, Math.PI / 4, 2, (nuint)2, Math.PI / 4);
        Assert.Equal(intSplines.SelectMany(spline => spline.Points), nativeSplines.SelectMany(spline => spline.Points));
    }

    [Fact]
    public void Integer_smoothing_preserves_Rust_i32_subtraction_and_norm_overflow_order()
    {
        static string Capture(PathI32 path)
        {
            try { return string.Concat(SubdivideSmooth.FindCorners(path, 1, false).Select(static value => value ? '1' : '0')); }
            catch (OverflowException) { return "panic"; }
        }

        var difference = new PathI32([new(int.MinValue, 0), new(int.MaxValue, 0), new(int.MaxValue, 1)]);
        var length = new PathI32([new(0, 0), new(50_000, 0), new(50_000, 1)]);
        var actual = $"difference-overflow={Capture(difference)}\nlength-overflow={Capture(length)}\n";
#if DEBUG
        const string fixtureName = "smooth-i32-overflow-debug.snap";
#else
        const string fixtureName = "smooth-i32-overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Spline", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Open_and_closed_smoothing_and_fit_chains_match_flo_curves_081_dotnet_golden()
    {
        var cases = new (string Name, PointF64[] Points, bool Closed)[]
        {
            ("open-straight", [new(0, 0), new(2, 0), new(4, 0), new(6, 0)], false),
            ("open-corners", [new(0, 0), new(3, 0), new(3, 3), new(8, 3), new(8, 8)], false),
            ("open-duplicates", [new(0, 0), new(0, 0), new(3, 0), new(3, 3), new(6, 3)], false),
            ("closed-square", [new(0, 0), new(6, 0), new(6, 6), new(0, 6), new(0, 0)], true),
            ("closed-concave", [new(0, 0), new(8, 0), new(8, 3), new(4, 3), new(4, 8), new(0, 8), new(0, 0)], true),
        };
        var output = new List<string>();
        foreach (var item in cases)
        {
            EmitSmooth($"{item.Name}-low", item.Points, item.Closed, .6, 8, 1, output);
            EmitSmooth($"{item.Name}-high", item.Points, item.Closed, 1.5, 4, 2, output);
        }

        var parameterPath = new[] { new PointF64(0,0),new(3,0),new(3,3),new(8,3),new(8,8) };
        foreach (var (name, threshold, outset, segment) in new (string Name,double Threshold,double Outset,double Segment)[]
        {
            ("negative",-1,-2,-1),
            ("zero-outset",0,0,1),
            ("nan",double.NaN,double.NaN,double.NaN),
            ("positive-infinity",double.PositiveInfinity,double.PositiveInfinity,double.PositiveInfinity),
            ("negative-infinity",double.NegativeInfinity,-1,0),
        })
            EmitSmooth($"parameter-{name}",parameterPath,false,threshold,outset,segment,output);
        EmitSmooth("parameter-sub-epsilon",[new(-2,0),new(-1,0),new(1,0),new(0,0)],false,.6,1e17,1.5,output);

        var actual = string.Join("\n", output) + "\n";
        var fixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Spline", "smooth-full-output-flo081-dotnet.snap");
        var fixture = File.ReadAllText(fixturePath).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Flo_curves_081_complete_fit_chains_match_dotnet_golden()
    {
        var output = new List<string>();
        Emit("sparse", [new(147,165),new(149,168),new(150,329)], 10, output);

        PointF64[] duplicates = [new(0,0),new(5,5),new(5,5),new(10,40)];
        Emit("duplicates", duplicates, 10, output);
        output.Add("[single]");
        output.AddRange(SubdivideSmooth.FitPointsWithBezier(duplicates,10).Select(Format));

        var fitEdges = new (string Name, PointF64[] Points, double Error)[]
        {
            ("empty", [], 10),
            ("singleton", [new(3,-4)], 10),
            ("two-points", [new(-2,1),new(8,5)], 10),
            ("three-collinear", [new(0,0),new(3,6),new(9,18)], 1),
            ("negative-tolerance", [new(0,0),new(1,3),new(4,2),new(7,0)], -1),
            ("nan-tolerance", [new(0,0),new(1,3),new(4,2),new(7,0)], double.NaN),
            ("infinite-tolerance", [new(0,0),new(1,3),new(4,2),new(7,0)], double.PositiveInfinity),
        };
        foreach (var (name, points, error) in fitEdges)
        {
            try
            {
                var curves = SubdivideSmooth.FitPointsWithBeziers(points, error);
                output.Add($"fit-edge|{name}|multi=return:{string.Join("/",curves.Select(curve=>string.Join(";",curve.Select(Format))))}");
            }
            catch { output.Add($"fit-edge|{name}|multi=panic"); }
            try
            {
                var curve = SubdivideSmooth.FitPointsWithBezier(points, error);
                output.Add($"fit-edge|{name}|single=return:{string.Join(";",curve.Select(Format))}");
            }
            catch { output.Add($"fit-edge|{name}|single=panic"); }
        }

        var sharp = new List<PointF64>();
        for (var i=0;i<=20;i++) sharp.Add(new(i*15.0,i*15.0));
        for (var i=1;i<=20;i++) sharp.Add(new(300+i*15.0,300-i*15.0));
        Emit("sharp",sharp,10,output);

        var boundary = Enumerable.Range(0,101).Select(i=>new PointF64(i,(i*i)/1000)).ToArray();
        Emit("block-boundary",boundary,.5,output);

        var closed = new PathF64([new(147,165),new(149,168),new(150,329),new(147,329),new(147,165)]);
        var spline = Spline.FromPathF64(closed,Math.PI/4);
        output.Add("[closed-path]");
        output.Add($"points={spline.Length}");
        output.AddRange(spline.Points.Select(Format));

        var actual = string.Join("\n",output)+"\n";
        var fixturePath = Path.Combine(AppContext.BaseDirectory,"Fixtures","Spline","flo081-controls-dotnet.snap");
        var fixture = File.ReadAllText(fixturePath).Replace("\r\n","\n");
        if(fixture!=actual)
        {
            var expectedLines=fixture.Split('\n');var actualLines=actual.Split('\n');var first=0;
            while(first<Math.Min(expectedLines.Length,actualLines.Length)&&expectedLines[first]==actualLines[first])first++;
            var expectedLine=first<expectedLines.Length?expectedLines[first]:"<end>";
            var actualLine=first<actualLines.Length?actualLines[first]:"<end>";
            Assert.Fail($"flo_curves 0.8.1 .NET golden differs at output line {first+1}: expected {expectedLine}, actual {actualLine}");
        }
    }

    [Fact]
    public void Spline_from_image_matches_flo_curves_081_dotnet_golden()
    {
        var output=new List<string>();
        EmitImage("donut",[
            "*******","*-----*","*-----*","*-----*","*-----*","*-----*","*******"],output);
        EmitImage("asymmetric",[
            "---*****---","--*******--","-*********-","***********","*****--****",
            "*****--****","***********","--*******--","---*****---"],output);
        EmitImage("jagged-hole",[
            "---***---","--*****--","-*******-","*********","****-****",
            "*********","-*******-","--*****--","---***---"],output);

        var actual=string.Join("\n",output)+"\n";
        var fixturePath=Path.Combine(AppContext.BaseDirectory,"Fixtures","Spline","image-splines-flo081-dotnet.snap");
        var fixture=File.ReadAllText(fixturePath).Replace("\r\n","\n");
        if(fixture!=actual)
        {
            var expectedLines=fixture.Split('\n');var actualLines=actual.Split('\n');var first=0;
            while(first<Math.Min(expectedLines.Length,actualLines.Length)&&expectedLines[first]==actualLines[first])first++;
            var expectedLine=first<expectedLines.Length?expectedLines[first]:"<end>";
            var actualLine=first<actualLines.Length?actualLines[first]:"<end>";
            Assert.Fail($"flo_curves 0.8.1 spline-from-image .NET golden differs at line {first+1}: expected {expectedLine}, actual {actualLine}");
        }
    }

    private static void EmitImage(string name,string[] rows,List<string> output)
    {
        var image=BinaryImage.FromString(string.Join("\n",rows));
        var splines=Cluster.ImageToSplines(image,Math.PI/4,2,(nuint)10,Math.PI/4);
        output.Add($"[{name}]");output.Add($"splines={splines.Count}");
        for(var i=0;i<splines.Count;i++)
        {
            output.Add($"spline={i} points={splines[i].Length}");
            output.AddRange(splines[i].Points.Select(Format));
        }
    }

    private static void Emit(string name,IReadOnlyList<PointF64> points,double error,List<string> output)
    {
        var curves=SubdivideSmooth.FitPointsWithBeziers(points,error);
        output.Add($"[{name}]");output.Add($"curves={curves.Length}");
        foreach(var curve in curves) output.AddRange(curve.Select(Format));
    }

    private static void EmitSmooth(string name, PointF64[] points, bool closed, double threshold, double outset, double segment, List<string> output)
    {
        var path = new PathF64(points);
        var corners = SubdivideSmooth.FindCorners(path, threshold, closed);
        var splices = SubdivideSmooth.FindSplicePoints(path, threshold, closed);
        output.Add($"[{name}] corners={Flags(corners)} splices={Flags(splices)}");
        var smooth = new bool[corners.Count];
        foreach (var mode in new[] { "corners", "smooth" })
        {
            IReadOnlyList<bool> mask = mode == "corners" ? corners : smooth;
            var result = SubdivideSmooth.SubdivideKeepCorners(path, mask, outset, segment, closed);
            output.Add($"subdivide-{mode} done={result.Done.ToString().ToLowerInvariant()} corners={Flags(result.Corners)} points={result.Path.Path.Count}{string.Concat(result.Path.Path.Select(FormatPair))}");
        }
        var curves = SubdivideSmooth.FitPointsWithBeziers(points, 1.5);
        output.Add($"fit curves={curves.Length}");
        foreach (var curve in curves)
        foreach (var point in curve)
            output.Add($"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16} {unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}");
    }

    private static string Format(PointF64 point)=>
        $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16} {unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}";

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
    public void Compound_path_empty_first_elements_and_spline_failures_match_pinned_rust()
    {
        static string Outcome(Action operation)
        {
            try { operation(); return "return"; }
            catch (ArgumentOutOfRangeException) { return "panic"; }
        }

        var output = new List<string>();
        var empty = new CompoundPath();
        output.Add("empty-collection-svg=" + Outcome(() =>
        {
            var (svg, offset) = empty.ToSvgString(true);
            Assert.Empty(svg);
            Assert.Equal(default, offset);
        }));

        var integer = new CompoundPath(); integer.AddPathI32(new PathI32());
        output.Add("empty-i32-svg=" + Outcome(() => integer.ToSvgString(true)));
        var floating = new CompoundPath(); floating.AddPathF64(new PathF64());
        output.Add("empty-f64-svg=" + Outcome(() => floating.ToSvgString(true)));
        var spline = new CompoundPath(); spline.AddSpline(new Spline());
        output.Add("empty-spline-svg=" + Outcome(() => spline.ToSvgString(true)));

        var nonemptySpline = new CompoundPath();
        nonemptySpline.AddSpline(new Spline([new(1, 1), new(2, 1), new(2, 2), new(3, 3)]));
        var reduceException = Assert.Throws<NotSupportedException>(() => nonemptySpline.Reduce(1.0));
        Assert.Equal("unimplemented!()", reduceException.Message);
        output.Add("spline-reduce=panic");
        var smoothException = Assert.Throws<NotSupportedException>(() => nonemptySpline.Smooth(1.0, 2.0, 10.0));
        Assert.Equal("unimplemented!()", smoothException.Message);
        output.Add("spline-smooth=panic");

        var actual = string.Join('\n', output) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", $"compound-path-failures-{(IsDebug() ? "debug" : "release")}.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);

        static bool IsDebug()
        {
#if DEBUG
            return true;
#else
            return false;
#endif
        }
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

    [Fact]
    public void Cluster_compound_contours_match_complete_pinned_paths_and_spline_bits_with_offset()
    {
        var image = new BinaryImage(15, 12);
        for (var y = 2; y < 9; y++)
        for (var x = 3; x < 12; x++)
            if (x == 3 || x == 11 || y == 2 || y == 8) image.SetPixel(x, y, true);
        var cluster = Assert.Single(image.ToClusters(false).Items);
        Assert.Equal(3, cluster.Rect.Left);
        Assert.Equal(2, cluster.Rect.Top);

        var output = new List<string>();
        EmitCompound("none", cluster.ToCompoundPath(PathSimplifyMode.None), output);
        EmitCompound("polygon", cluster.ToCompoundPath(PathSimplifyMode.Polygon), output);
        EmitCompound("spline", cluster.ToCompoundPath(PathSimplifyMode.Spline, Math.PI / 4, 2, 10, Math.PI / 4), output);

        var actual = string.Join("\n", output) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "cluster-compound-contours.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Open_smoothing_corners_splices_and_full_subdivision_match_pinned_bits()
    {
        var path = new PathF64([new(0, 0), new(10, 0), new(10, 10)]);
        var corners = SubdivideSmooth.FindCorners(path, 1, false);
        var splices = SubdivideSmooth.FindSplicePoints(path, 1, false);
        var (subdivided, outputCorners, done) = SubdivideSmooth.SubdivideKeepCorners(path, new bool[path.Path.Count], 8, 1, false);
        var output = new List<string>
        {
            $"corners={Flags(corners)}",
            $"splices={Flags(splices)}",
            $"done={done.ToString().ToLowerInvariant()} output-corners={Flags(outputCorners)}",
            $"subdivided={subdivided.Path.Count}{string.Concat(subdivided.Path.Select(FormatPair))}"
        };

        var actual = string.Join("\n", output) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Spline", "smooth-open-output.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    private static string Flags(IEnumerable<bool> flags) => string.Concat(flags.Select(static value => value ? '1' : '0'));

    private static void EmitCompound(string name, CompoundPath compound, List<string> output)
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
                    output.Add($"path={index} f64" + string.Concat(floating.Value.Path.Select(FormatPair)));
                    break;
                case CompoundPathElement.SplinePath spline:
                    output.Add($"path={index} spline" + string.Concat(spline.Value.Points.Select(FormatPair)));
                    break;
                default:
                    throw new InvalidOperationException($"Unknown compound path element {compound.Paths[index].GetType().Name}");
            }
        }
    }

    private static ulong CanonicalBits(double value)
    {
        var bits=unchecked((ulong)BitConverter.DoubleToInt64Bits(value));
        return (bits&0x7ff0000000000000UL)==0x7ff0000000000000UL&&(bits&0x000fffffffffffffUL)!=0
            ?0x7ff8000000000000UL:bits;
    }

    private static string FormatPair(PointF64 point) => $" {CanonicalBits(point.X):x16},{CanonicalBits(point.Y):x16}";
}
