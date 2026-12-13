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
    public void Path_walker_matches_full_pinned_winding_sequences_for_rectangle_concavity_and_hole()
    {
        static PointI32[] Walk(string mask,PointI32 start,bool clockwise) =>
            new PathWalker(BinaryImage.FromString(mask),start,clockwise).ToArray();

        const string rectangle="***\n***\n";
        Assert.Equal([new(0,0),new(3,0),new(3,2),new(0,2),new(0,0)],Walk(rectangle,new(0,0),true));
        Assert.Equal([new(0,0),new(0,2),new(3,2),new(3,0),new(0,0)],Walk(rectangle,new(0,0),false));

        const string concave="***\n*--\n***\n";
        Assert.Equal([new(0,0),new(3,0),new(3,1),new(1,1),new(1,2),new(3,2),new(3,3),new(0,3),new(0,0)],
            Walk(concave,new(0,0),true));
        Assert.Equal([new(0,0),new(0,3),new(3,3),new(3,2),new(1,2),new(1,1),new(3,1),new(3,0),new(0,0)],
            Walk(concave,new(0,0),false));

        const string ring="*****\n*---*\n*---*\n*---*\n*****\n";
        Assert.Equal([new(0,0),new(5,0),new(5,5),new(0,5),new(0,0)],Walk(ring,new(0,0),true));
        Assert.Equal([new(1,1),new(4,1),new(4,4),new(1,4),new(1,1)],Walk(ring,new(1,1),true));
    }

    [Fact]
    public void Path_walker_matches_pinned_singleton_and_one_pixel_wide_contours_and_failure()
    {
        static PointI32[] Walk(string mask,PointI32 start,bool clockwise) =>
            new PathWalker(BinaryImage.FromString(mask),start,clockwise).ToArray();

        Assert.Equal([new(0,0),new(1,0),new(1,1),new(0,1),new(0,0)],Walk("*\n",new(0,0),true));
        Assert.Equal([new(0,0),new(3,0),new(3,1),new(0,1),new(0,0)],Walk("***\n",new(0,0),true));
        Assert.Equal([new(0,0),new(0,3),new(1,3),new(1,0),new(0,0)],Walk("*\n*\n*\n",new(0,0),false));
        Assert.Throws<InvalidOperationException>(() => Walk("**\n**\n",new(8,8),true));
    }

    [Fact]
    public void Polygon_mode_image_paths_match_pinned_walker_and_simplifier_outputs()
    {
        Assert.Equal([new(0,0),new(2,1),new(0,2),new(0,0)],
            PathI32.ImageToPath(BinaryImage.FromString("**\n*-\n"),true,PathSimplifyMode.Polygon).Path);
        Assert.Equal([new(0,0),new(1,2),new(2,0),new(0,0)],
            PathI32.ImageToPath(BinaryImage.FromString("**\n*-\n"),false,PathSimplifyMode.Polygon).Path);
        Assert.Equal([new(0,0),new(3,1),new(3,3),new(0,3),new(0,0)],
            PathI32.ImageToPath(BinaryImage.FromString("***\n*--\n***\n"),true,PathSimplifyMode.Polygon).Path);
    }

    [Fact]
    public void Path_offset_and_float_conversion_preserve_point_order()
    {
        var path = new PathI32([new(2,3), new(-1,4)]);
        path.Offset(new(5,-2));
        Assert.Equal(new[] { new PointI32(7,1), new(4,2) }, path.Path);
        Assert.Equal(new[] { new PointF64(7,1), new(4,2) }, path.ToPathF64().Path);
    }

    [Fact]
    public void Compound_path_svg_uses_first_point_as_local_origin()
    {
        var compound = new CompoundPath();
        compound.AddPathI32(new PathI32([new(1,1), new(2,1), new(2,2), new(1,1)]));
        var (svg, offset) = compound.ToSvgString(true);
        Assert.Equal("M0,0 L1,0 L1,1 Z ", svg);
        Assert.Equal(new PointF64(1,1), offset);
    }

    [Fact]
    public void Cluster_contour_conversion_keeps_enclosed_holes_as_ordered_paths()
    {
        var image = BinaryImage.FromString("*****\n*---*\n*---*\n*---*\n*****\n");
        var cluster = Assert.Single(image.ToClusters().Items);
        var paths = cluster.ToCompoundPath().Paths;
        Assert.Equal(2, paths.Count);
        var outer = Assert.IsType<CompoundPathElement.IntegerPath>(paths[0]).Value;
        var hole = Assert.IsType<CompoundPathElement.IntegerPath>(paths[1]).Value;
        Assert.Equal(outer[0], outer[^1]);
        Assert.Equal(hole[0], hole[^1]);
        Assert.All(hole.Path, p => Assert.InRange(p.X, 1, 4));
        Assert.All(hole.Path, p => Assert.InRange(p.Y, 1, 4));
    }

    [Fact]
    public void One_pixel_opening_does_not_create_a_hole_and_pins_the_pinched_contour()
    {
        var image = new BinaryImage(9, 9);
        for (var x = 1; x < 8; x++) { image.SetPixel(x, 1, x != 4); image.SetPixel(x, 7, true); }
        for (var y = 1; y < 8; y++) { image.SetPixel(1, y, true); image.SetPixel(7, y, true); }
        var offset = new PointI32(-3, 5);

        var none = Cluster.ImageToCompoundPath(offset, image, PathSimplifyMode.None);
        Assert.Single(none.Paths);
        Assert.Equal(new[]
        {
            new PointI32(-2,6), new(1,6), new(1,7), new(-1,7), new(-1,12), new(4,12),
            new(4,7), new(2,7), new(2,6), new(5,6), new(5,13), new(-2,13), new(-2,6),
        }, Assert.IsType<CompoundPathElement.IntegerPath>(none.Paths[0]).Value.Path);

        var polygon = Cluster.ImageToCompoundPath(offset, image, PathSimplifyMode.Polygon);
        Assert.Single(polygon.Paths);
        Assert.Equal(new[]
        {
            new PointI32(-2,6), new(1,7), new(-1,7), new(-1,12), new(4,12), new(4,7),
            new(2,6), new(5,6), new(5,13), new(-2,13), new(-2,6),
        }, Assert.IsType<CompoundPathElement.IntegerPath>(polygon.Paths[0]).Value.Path);
    }

    [Fact]
    public void Diagonal_touching_pixels_pin_component_order_and_the_eight_connected_contour()
    {
        var image = BinaryImage.FromString("*-\n-*");
        var fourConnected = image.ToClusters(diagonal: false);
        Assert.Equal(2, fourConnected.Count);
        Assert.Equal(new[] { new PointI32(0,0) }, fourConnected[0].Points);
        Assert.Equal(new[] { new PointI32(1,1) }, fourConnected[1].Points);
        Assert.Equal(new[] { new PointI32(0,0), new(1,0), new(1,1), new(0,1), new(0,0) },
            Assert.IsType<CompoundPathElement.IntegerPath>(fourConnected[0].ToCompoundPath().Paths[0]).Value.Path);
        Assert.Equal(new[] { new PointI32(1,1), new(2,1), new(2,2), new(1,2), new(1,1) },
            Assert.IsType<CompoundPathElement.IntegerPath>(fourConnected[1].ToCompoundPath().Paths[0]).Value.Path);

        var eightConnected = image.ToClusters(diagonal: true);
        Assert.Single(eightConnected.Items);
        Assert.Equal(new[] { new PointI32(0,0), new(1,1) }, eightConnected[0].Points);
        Assert.Equal(new[]
        {
            new PointI32(0,0), new(1,0), new(1,1), new(2,1), new(2,2), new(1,2), new(1,0), new(0,0),
        }, Assert.IsType<CompoundPathElement.IntegerPath>(eightConnected[0].ToCompoundPath().Paths[0]).Value.Path);
    }

    [Fact]
    public void Corner_touching_enclosed_hole_keeps_both_pinned_contours()
    {
        var image = new BinaryImage(7, 7);
        for (var y = 1; y < 6; y++)
        for (var x = 1; x < 6; x++)
            if (x < 2 || x >= 5 || y < 2 || y >= 5) image.SetPixel(x, y, true);
        image.SetPixel(1, 1, false);

        var cluster = Assert.Single(image.ToClusters(diagonal: false).Items);
        var none = cluster.ToCompoundPath(PathSimplifyMode.None);
        Assert.Equal(2, none.Paths.Count);
        Assert.Equal(new[] { new PointI32(2,1), new(6,1), new(6,6), new(1,6), new(1,2), new(2,2), new(2,1) },
            Assert.IsType<CompoundPathElement.IntegerPath>(none.Paths[0]).Value.Path);
        Assert.Equal(new[] { new PointI32(2,2), new(2,5), new(5,5), new(5,2), new(2,2) },
            Assert.IsType<CompoundPathElement.IntegerPath>(none.Paths[1]).Value.Path);

        var polygon = cluster.ToCompoundPath(PathSimplifyMode.Polygon);
        Assert.Equal(2, polygon.Paths.Count);
        Assert.Equal(new[] { new PointI32(2,1), new(6,1), new(6,6), new(1,6), new(2,1) },
            Assert.IsType<CompoundPathElement.IntegerPath>(polygon.Paths[0]).Value.Path);
        Assert.Equal(new[] { new PointI32(2,2), new(2,5), new(5,5), new(5,2), new(2,2) },
            Assert.IsType<CompoundPathElement.IntegerPath>(polygon.Paths[1]).Value.Path);
    }

    [Fact]
    public void Checkerboard_components_pin_four_connected_paths_and_eight_connected_failure()
    {
        var image = BinaryImage.FromString("*-*\n-*-\n*-*");
        var fourConnected = image.ToClusters(diagonal: false);
        Assert.Equal(5, fourConnected.Count);
        Assert.Equal(new[]
        {
            new BoundingRect(0,0,1,1), new(2,0,3,1), new(1,1,2,2), new(0,2,1,3), new(2,2,3,3),
        }, fourConnected.Items.Select(cluster => cluster.Rect));
        PointI32[][] paths =
        [
            [new(0,0), new(1,0), new(1,1), new(0,1), new(0,0)],
            [new(2,0), new(3,0), new(3,1), new(2,1), new(2,0)],
            [new(1,1), new(2,1), new(2,2), new(1,2), new(1,1)],
            [new(0,2), new(1,2), new(1,3), new(0,3), new(0,2)],
            [new(2,2), new(3,2), new(3,3), new(2,3), new(2,2)],
        ];
        for (var i = 0; i < paths.Length; i++)
            Assert.Equal(paths[i], Assert.IsType<CompoundPathElement.IntegerPath>(fourConnected[i].ToCompoundPath().Paths[0]).Value.Path);

        var eightConnected = Assert.Single(image.ToClusters(diagonal: true).Items);
        Assert.Equal((nuint)5, eightConnected.Size);
        Assert.Equal(new BoundingRect(0,0,3,3), eightConnected.Rect);
        Assert.Throws<InvalidOperationException>(() => eightConnected.ToCompoundPath());
    }

    [Fact]
    public void Contour_offset_overflow_matches_rust_build_profile()
    {
        var image = BinaryImage.FromString("*");
        var offset = new PointI32(int.MaxValue, 0);
#if DEBUG
        Assert.Throws<OverflowException>(() => Cluster.ImageToCompoundPath(offset, image, PathSimplifyMode.None));
#else
        var paths = Cluster.ImageToCompoundPath(offset, image, PathSimplifyMode.None);
        Assert.Equal(new[]
        {
            new PointI32(int.MaxValue,0), new(int.MinValue,0), new(int.MinValue,1), new(int.MaxValue,1), new(int.MaxValue,0),
        }, Assert.IsType<CompoundPathElement.IntegerPath>(paths.Paths[0]).Value.Path);
#endif
    }

    [Fact]
    public void Shape_rasterizers_match_pinned_circle_ellipse_and_rounded_rect_fixtures()
    {
        Assert.Equal("***\n***\n***\n", Shape.Circle(3, 3).Image.ToString());
        Assert.Equal("-***-\n*****\n*****\n*****\n-***-\n", Shape.Circle(5, 5).Image.ToString());
        Assert.Equal("--***--\n-*****-\n*******\n*******\n*******\n-*****-\n--***--\n", Shape.Circle(7, 7).Image.ToString());
        Assert.Equal("--***--\n*******\n*******\n*******\n--***--\n", Shape.Ellipse(7, 5).Image.ToString());
        Assert.Equal("--*******--\n-*********-\n***********\n***********\n***********\n***********\n***********\n-*********-\n--*******--\n", Shape.RoundedRect(BoundingRect.NewXYWH(0, 0, 11, 9), 4).Image.ToString());
    }

    [Fact]
    public void Spiral_walker_matches_pinned_small_region_sequences()
    {
        Assert.Empty(new SpiralWalker(0));
        Assert.Equal(new[] { new PointI32(0,0) }, new SpiralWalker(1));
        Assert.Equal(new[] { new PointI32(0,0), new(1,0), new(1,1), new(0,1) }, new SpiralWalker(2));
        Assert.Equal(new[] { new PointI32(1,1), new(2,1), new(2,2), new(1,2), new(0,2), new(0,1), new(0,0), new(1,0), new(2,0), new(3,0), new(3,1), new(3,2), new(3,3), new(2,3), new(1,3), new(0,3) }, new SpiralWalker(4));
    }

    [Fact]
    public void Spiral_walker_preserves_native_size_and_area_overflow_profile()
    {
#if DEBUG
        Assert.Throws<OverflowException>(() => new SpiralWalker(nuint.MaxValue));
        const string actual = "debug=panic\n";
#else
        var walker = new SpiralWalker(nuint.MaxValue);
        Assert.Equal(nuint.MaxValue, walker.Size);
        Assert.Equal((nuint)1, walker.Area);
        using var iterator = walker.GetEnumerator();
        Assert.True(iterator.MoveNext());
        var first = iterator.Current;
        Assert.False(iterator.MoveNext());
        var actual = $"release=area={walker.Area};first=Some(({first.X}, {first.Y}));second=None\n";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "spiral-usize.snap")).Replace("\r\n", "\n");
        var fixtureLines = fixture.Split('\n', StringSplitOptions.RemoveEmptyEntries);
#if DEBUG
        const string expected = "debug=panic";
#else
        const string expected = "release=area=1;first=Some((0, 0));second=None";
#endif
        Assert.Contains(expected, fixtureLines);
        Assert.Equal(expected + "\n", actual);
    }

    [Fact]
    public void Circle_and_ellipse_classification_matches_pinned_shape_cases()
    {
        Assert.True(Shape.Circle(5,5).IsCircle());
        Assert.True(Shape.Circle(7,7).IsCircle());
        Assert.False(Shape.From(BinaryImage.FromString("***\n***\n***\n")).IsCircle());
        Assert.False(Shape.From(BinaryImage.FromString("*****\n*****\n*****\n*****\n*****\n")).IsCircle());
    }

    [Fact]
    public void Closed_path_reduce_preserves_extremes_and_drops_degenerate_shapes()
    {
        var path=new PathI32([new(0,0),new(1,0),new(10,0),new(10,9),new(10,10),new(0,10),new(0,9),new(0,0)]);
        Assert.Equal(new[]{new PointI32(0,0),new(10,0),new(10,10),new(0,10),new(0,0)},path.Reduce(1)!.Path);
        var square=new PathI32([new(0,0),new(1,0),new(1,1),new(0,1),new(0,0)]);
        Assert.Equal(square.Path,square.Reduce(.5)!.Path);
        Assert.Null(new PathI32([new(0,0),new(1,0),new(1,1),new(0,1),new(0,0)]).Reduce(2));
        Assert.Throws<InvalidOperationException>(()=>new PathI32().Reduce(1));
    }

    [Fact]
    public void Path_reduction_matches_all_pinned_closed_path_outputs_and_failure_cases()
    {
        static string Capture(string name, PathI32 path, double tolerance)
        {
            try
            {
                var reduced = path.Reduce(tolerance);
                return $"{name}|{(reduced is null ? "none" : string.Join(';', reduced.Path.Select(p => $"{p.X},{p.Y}")))}";
            }
            catch (InvalidOperationException)
            {
                return $"{name}|panic";
            }
        }

        static PathI32 P(params (int X, int Y)[] points) => new(points.Select(p => new PointI32(p.X, p.Y)));
        var actual = string.Join('\n', new[]
        {
            Capture("reduce-noop", P((0,0),(1,0),(1,1),(0,1),(0,0)), .5),
            Capture("reduce-empty-shape", P((0,0),(1,0),(1,1),(0,1),(0,0)), 2),
            Capture("reduce-noop-2", P((0,0),(1,0),(10,0),(10,9),(10,10),(0,10),(0,9),(0,0)), .5),
            Capture("reduce", P((0,0),(1,0),(10,0),(10,9),(10,10),(0,10),(0,9),(0,0)), 1),
            Capture("reduce-shuffle", P((0,0),(1,0),(10,0),(10,10),(9,9),(0,9),(0,10),(0,0)), 1),
            Capture("diamond-noop", P((0,0),(1,1),(0,2),(-1,1),(0,0)), .5),
            Capture("diamond", P((0,0),(10,10),(9,9),(0,20),(0,19),(-10,10),(-10,9),(0,0)), 2),
            Capture("triangle-noop", P((0,0),(1,1),(0,1),(0,0)), .5),
            Capture("triangle-degenerate", P((0,0),(10,10),(0,1),(0,0)), 2),
            Capture("empty-path", new PathI32(), 1),
            Capture("open-path", P((0,0),(1,0),(1,1)), 1),
        }) + "\n";

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "reduce.snap"));
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Floating_path_reduction_matches_full_coordinate_bits_and_tolerance_edges()
    {
        static string Capture(string name, PathF64 path, double tolerance)
        {
            try
            {
                var reduced = path.Reduce(tolerance);
                return $"{name}|{(reduced is null ? "none" : string.Join(';', reduced.Path.Select(p =>
                    $"{BitConverter.DoubleToUInt64Bits(p.X):x16},{BitConverter.DoubleToUInt64Bits(p.Y):x16}")))}";
            }
            catch (InvalidOperationException)
            {
                return $"{name}|panic";
            }
        }

        static PathF64 P(params (double X, double Y)[] points) => new(points.Select(p => new PointF64(p.X, p.Y)));
        var redundant = new[] { (0d,0d),(.4,0d),(4d,0d),(4d,.4),(4d,4d),(0d,4d),(0d,3.6),(0d,0d) };
        var actual = string.Join('\n', new[]
        {
            Capture("fractional-noop", P((.25,.5),(3.25,.5),(3.25,2.5),(.25,2.5),(.25,.5)), .5),
            Capture("fractional-redundant", P(redundant), 1),
            Capture("fractional-half-tolerance", P(redundant), .5),
            Capture("negative-tolerance", P(redundant), -1),
            Capture("nan-tolerance", P(redundant), double.NaN),
            Capture("infinite-tolerance", P(redundant), double.PositiveInfinity),
            Capture("empty-path", new PathF64(), 1),
            Capture("open-path", P((0d,0d),(1d,0d),(1d,1d)), 1),
        }) + "\n";

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "f64-reduce.snap"));
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Exported_path_point_list_reducers_match_full_pinned_rust_outputs()
    {
        static string I32(IEnumerable<PointI32> points) => string.Join(';', points.Select(p => $"{p.X},{p.Y}"));
        static string F64(IEnumerable<PointF64> points) => string.Join(';', points.Select(p =>
            $"{BitConverter.DoubleToUInt64Bits(p.X):x16},{BitConverter.DoubleToUInt64Bits(p.Y):x16}"));

        var integers = new[] { new PointI32(0, 0), new(1, 1), new(2, 0), new(3, 2), new(4, 0), new(5, 0) };
        var floats = new[] { new PointF64(.25, .5), new(.75, .75), new(1.25, .5), new(1.75, 1.5), new(2.25, .5), new(2.75, .5) };
        var actual = string.Join('\n', new[]
        {
            $"i32-radial|{I32(PathSimplificationAlgorithms.SimplifyRadialDistance(integers, 1))}",
            $"i32-douglas|{I32(PathSimplificationAlgorithms.SimplifyDouglasPeucker(integers, 1))}",
            $"i32-reduce|{I32(PathSimplificationAlgorithms.Reduce(integers, 1))}",
            $"i32-zero-tolerance|{I32(PathSimplificationAlgorithms.Reduce(integers, 0))}",
            $"empty-radial|{I32(PathSimplificationAlgorithms.SimplifyRadialDistance(Array.Empty<PointI32>(), 1))}",
            $"empty-reduce|{I32(PathSimplificationAlgorithms.Reduce(Array.Empty<PointI32>(), 1))}",
            $"empty-douglas|{CaptureEmptyDouglasPeucker()}",
            $"f64-radial|{F64(PathSimplificationAlgorithms.SimplifyRadialDistance(floats, .25))}",
            $"f64-douglas|{F64(PathSimplificationAlgorithms.SimplifyDouglasPeucker(floats, .25))}",
            $"f64-reduce|{F64(PathSimplificationAlgorithms.Reduce(floats, .5))}",
            $"f64-zero-tolerance|{F64(PathSimplificationAlgorithms.Reduce(floats, 0))}",
            $"f64-negative-tolerance|{F64(PathSimplificationAlgorithms.Reduce(floats, -.5))}",
            $"f64-nan-tolerance|{F64(PathSimplificationAlgorithms.Reduce(floats, double.NaN))}",
            $"f64-infinite-tolerance|{F64(PathSimplificationAlgorithms.Reduce(floats, double.PositiveInfinity))}",
        }) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "reduction-algorithms.snap"));
        Assert.Equal(fixture, actual);

        static string CaptureEmptyDouglasPeucker()
        {
            try { PathSimplificationAlgorithms.SimplifyDouglasPeucker(Array.Empty<PointI32>(), 1); return "returned"; }
            catch (InvalidOperationException) { return "panic"; }
        }
    }

    [Fact]
    public void Public_path_simplifiers_match_the_two_pinned_rust_passes()
    {
        Assert.Equal([Dir.Up, Dir.Right, Dir.Down, Dir.Left], Enum.GetValues<Dir>());
        var staircase = new PathI32([new(0,0), new(1,0), new(1,1), new(2,1), new(2,2), new(0,2), new(0,0)]);
        Assert.Equal(new[] { new PointI32(0,0), new(1,0), new(2,1), new(2,2), new(0,2), new(0,0) },
            PathSimplify.RemoveStaircase(staircase, clockwise: true).Path);
        Assert.Equal(new[] { new PointI32(0,0), new(1,1), new(0,2), new(0,0) },
            PathSimplify.RemoveStaircase(staircase, clockwise: false).Path);

        var penalty = new PathI32([new(0,0), new(1,0), new(2,2), new(3,0)]);
        Assert.Equal(new[] { new PointI32(0,0), new(2,2), new(3,0) }, PathSimplify.LimitPenalties(penalty).Path);
        Assert.Equal(new[] { new PointI32(0,0), new(3,0) }, PathSimplify.LimitPenalties(new([new(0,0), new(1,0), new(2,0), new(3,0)])).Path);
        Assert.Empty(PathSimplify.RemoveStaircase(new(), true).Path);
        Assert.Empty(PathSimplify.LimitPenalties(new()).Path);
        Assert.Throws<ArgumentNullException>(() => PathSimplify.LimitPenalties(null!));
    }

    [Fact]
    public void Public_path_simplifiers_match_extreme_i32_overflow_profiles()
    {
        var path = new PathI32([new(int.MinValue, 0), new(0, 0), new(int.MaxValue, 1)]);
        var staircase = Capture(() => PathSimplify.RemoveStaircase(path, clockwise: true));
        var penalties = Capture(() => PathSimplify.LimitPenalties(path));
#if DEBUG
        Assert.Equal("panic", staircase);
        Assert.Equal("panic", penalties);
#else
        Assert.Equal("ok:-2147483648,0;0,0;2147483647,1", staircase);
        Assert.Equal("ok:-2147483648,0;2147483647,1", penalties);
#endif

        static string Capture(Func<PathI32> simplify)
        {
            try
            {
                var output = simplify().Path;
                return "ok:" + string.Join(';', output.Select(point => $"{point.X},{point.Y}"));
            }
            catch (OverflowException) { return "panic"; }
        }
    }

    [Fact]
    public void Seeded_public_path_simplifiers_match_complete_pinned_outputs_and_failures()
    {
        static ulong Next(ref ulong state)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return state;
        }
        static int Coordinate(ref ulong state, int caseIndex, int index)
        {
            var value = Next(ref state);
            return ((caseIndex + index) % 5) switch
            {
                0 => (int)(value % 201) - 100,
                1 => (int)(value % 60001) - 30000,
                2 => new[] { int.MinValue, int.MinValue + 1, -1, 0, 1, int.MaxValue - 1, int.MaxValue }[(int)(value % 7)],
                _ => unchecked((int)(uint)value),
            };
        }
        static string Points(IEnumerable<PointI32> points) => string.Join(';', points.Select(point => $"{point.X},{point.Y}"));
        static string Capture(Func<PathI32> simplify)
        {
            try { return "ok:" + Points(simplify().Path); }
            catch (OverflowException) { return "panic"; }
        }

        var state = 0x51A7_5EED_0D15_CA11UL;
        var lines = new List<string>(256);
        for (var caseIndex = 0; caseIndex < 256; caseIndex++)
        {
            var length = 3 + (int)(Next(ref state) % 20);
            var points = new PointI32[length];
            for (var index = 0; index < length; index++)
                points[index] = new(Coordinate(ref state, caseIndex, index), Coordinate(ref state, caseIndex, index + 1));
            var path = new PathI32(points);
            lines.Add($"case={caseIndex:000}|input={Points(points)}" +
                $"|stair-cw={Capture(() => PathSimplify.RemoveStaircase(path, true))}" +
                $"|stair-ccw={Capture(() => PathSimplify.RemoveStaircase(path, false))}" +
                $"|penalties={Capture(() => PathSimplify.LimitPenalties(path))}");
        }

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "simplify-random-debug.snap";
#else
        const string fixtureName = "simplify-random-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", fixtureName)).Replace("\r\n", "\n");
        if (fixture != actual)
        {
            var expectedLines = fixture.Split('\n');
            var actualLines = actual.Split('\n');
            var first = 0;
            while (first < Math.Min(expectedLines.Length, actualLines.Length) && expectedLines[first] == actualLines[first]) first++;
            Assert.Fail($"Path simplification output differs at line {first + 1}: Rust [{expectedLines.ElementAtOrDefault(first)}], .NET [{actualLines.ElementAtOrDefault(first)}]");
        }
    }
}
