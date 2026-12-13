using Xunit;

namespace VisionCortex.Tests;

public sealed class TileMapTests
{
    [Fact]
    public void Explicit_tile_size_roundtrips_clamped_points_and_reports_grid()
    {
        var map = new TileMap<int>(100, 100, 10);
        Assert.Equal((10,10),(map.Columns,map.Rows));
        map.AddPoint(new(5,5), 42);
        map.AddPoint(new(-10,200), 7);
        Assert.Equal(new[] {42}, map.QueryPoint(new(5,5)));
        Assert.Equal(new[] {7}, map.QueryPoint(new(0,99)));
    }

    [Fact]
    public void Rectangle_add_and_query_touch_perimeter_tiles_once()
    {
        var map = new TileMap<int>(40,40,10);
        map.AddRect(BoundingRect.NewXYWH(0,0,30,30), 9);
        var result = map.QueryRect(BoundingRect.NewXYWH(0,0,30,30));
        Assert.Equal(12, result.Count);
        Assert.All(result, bucket => Assert.Equal(new[] {9}, bucket));
    }

    [Fact]
    public void Default_tile_size_and_invalid_small_canvas_follow_upstream_guard()
    {
        var map = new TileMap<int>(1920,1080);
        Assert.Equal(192,map.TileSize);
        Assert.Equal(10,map.Columns);
        Assert.Equal(6,map.Rows);
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileMap<int>(8,8));
    }

    [Fact]
    public void Default_and_explicit_empty_dimensions_match_pinned_failure_behavior()
    {
        for (var dimension = 0; dimension < 10; dimension++)
            Assert.Throws<ArgumentOutOfRangeException>(() => new TileMap<int>(dimension, dimension));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileMap<int>(10, 10, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TileMap<int>(10, 10, -1));

        var empty = new TileMap<int>(0, 0, 10);
        Assert.Equal((0, 0), (empty.Columns, empty.Rows));
        Assert.Throws<InvalidOperationException>(() => empty.AddPoint(new(0, 0), 1));
        Assert.Throws<InvalidOperationException>(() => empty.QueryRect(new(0, 0, 0, 0)));
    }

    [Fact]
    public void Tile_grid_dimension_overflow_matches_pinned_rust_profiles()
    {
        static string AfterConstruction(TileMap<int> map)
        {
            try { map.AddPoint(new(0, 0), 1); return "construct=ok|add=ok"; }
            catch (Exception) { return "construct=ok|add=panic"; }
        }
        static string Explicit(string name, int width, int height, int tileSize)
        {
            try { return $"{name}|{AfterConstruction(new TileMap<int>(width, height, tileSize))}"; }
            catch (Exception) { return $"{name}|construct=panic"; }
        }
        static string Default(string name, int width, int height)
        {
            try { return $"{name}|{AfterConstruction(new TileMap<int>(width, height))}"; }
            catch (Exception) { return $"{name}|construct=panic"; }
        }

        var actual = string.Join('\n', new[]
        {
            Default("default-max-zero", int.MaxValue, 0),
            Default("default-zero-max", 0, int.MaxValue),
            Explicit("explicit-max-zero", int.MaxValue, 0, 2),
            Explicit("explicit-zero-max", 0, int.MaxValue, 2),
            Explicit("explicit-min-width-zero-height", int.MinValue, 0, 2),
            Explicit("explicit-near-max-addition", int.MaxValue - 1, 0, 2),
            Explicit("explicit-max-max-max-tile", int.MaxValue, int.MaxValue, int.MaxValue),
            Explicit("explicit-min-max-tile", int.MinValue, 0, int.MaxValue),
            Explicit("negative-width-zero-height", -10, 0, 2),
            Explicit("negative-both", -10, -10, 2),
            Explicit("negative-width-positive-height", -10, 10, 2),
            Explicit("positive-width-negative-height", 10, -10, 2),
            Explicit("zero-width-regular-height", 0, 100, 10),
            Explicit("regular-width-zero-height", 100, 0, 10),
        }) + "\n";
#if DEBUG
        const string fixtureName = "overflow-debug.snap";
#else
        const string fixtureName = "overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "TileMap", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Point_queries_keep_same_tile_items_and_clamp_outside_points()
    {
        var map = new TileMap<int>(100, 100, 10);
        map.AddPoint(new(0, 0), 1);
        map.AddPoint(new(9, 9), 2);
        map.AddPoint(new(10, 0), 3);
        map.AddPoint(new(200, 200), 7);

        Assert.Equal(new[] { 1, 2 }, map.QueryPoint(new(0, 0)));
        Assert.Equal(new[] { 3 }, map.QueryPoint(new(10, 0)));
        Assert.Equal(new[] { 7 }, map.QueryPoint(new(99, 99)));
        Assert.Empty(map.QueryPoint(new(50, 50)));
    }

    [Fact]
    public void Rectangle_queries_visit_edge_tiles_skip_interiors_and_deduplicate()
    {
        var map = new TileMap<int>(100, 100, 10);
        map.AddPoint(new(5, 5), 1);
        map.AddPoint(new(15, 5), 2);
        map.AddPoint(new(25, 5), 3);
        map.AddPoint(new(50, 50), 9);

        var spanning = map.QueryRect(new(0, 0, 29, 9)).SelectMany(bucket => bucket).Order().ToArray();
        Assert.Equal(new[] { 1, 2, 3 }, spanning);
        var large = map.QueryRect(new(0, 0, 99, 99)).SelectMany(bucket => bucket).ToArray();
        Assert.DoesNotContain(9, large);

        map.AddPoint(new(1, 1), 4);
        Assert.Single(map.QueryRect(new(0, 0, 5, 5)));
    }

    [Fact]
    public void Rectangle_insertion_fills_each_perimeter_tile_and_skips_the_center()
    {
        var map = new TileMap<int>(100, 100, 10);
        map.AddRect(new(0, 0, 29, 29), 7);

        Assert.Empty(map.QueryPoint(new(15, 15)));
        Assert.Equal(new[] { 7 }, map.QueryPoint(new(5, 5)));
        Assert.Equal(new[] { 7 }, map.QueryPoint(new(25, 5)));
        Assert.Equal(new[] { 7 }, map.QueryPoint(new(5, 25)));
        Assert.Equal(new[] { 7 }, map.QueryPoint(new(25, 25)));
        Assert.Equal(new[] { 7 }, map.QueryPoint(new(15, 5)));
        Assert.Equal(new[] { 7 }, map.QueryPoint(new(5, 15)));

        var single = new TileMap<int>(100, 100, 10);
        single.AddRect(new(0, 0, 5, 5), 3);
        Assert.Equal(new[] { 3 }, single.QueryPoint(new(0, 0)));
    }

    [Fact]
    public void Rectangle_queries_find_crossing_perimeters_without_matching_disjoint_rectangles()
    {
        var map = new TileMap<int>(100, 100, 10);
        map.AddRect(new(0, 0, 49, 49), 1);
        map.AddRect(new(70, 70, 89, 89), 2);

        var crossing = map.QueryRect(new(15, 15, 59, 59)).SelectMany(bucket => bucket).ToArray();
        Assert.Contains(1, crossing);
        Assert.DoesNotContain(2, crossing);
    }

    [Fact]
    public void Seeded_rectangles_and_points_match_complete_pinned_tile_queries()
    {
        var map = new TileMap<int>(83, 61, 9);
        var rng = new Lcg(0x51A7);
        var rectangles = new List<BoundingRect>();
        for (var i = 0; i < 20; i++)
        {
            var x = rng.Range(-12, 96); var y = rng.Range(-12, 74);
            var width = rng.Range(1, 38); var height = rng.Range(1, 34);
            var rect = BoundingRect.NewXYWH(x, y, width, height);
            map.AddRect(rect, 1000 + i);
            rectangles.Add(rect);
        }
        var points = new List<PointI32>();
        for (var i = 0; i < 30; i++)
        {
            var point = new PointI32(rng.Range(-12, 96), rng.Range(-12, 74));
            map.AddPoint(point, i);
            points.Add(point);
        }

        var output = new List<string> { $"grid={map.Columns}x{map.Rows} size={map.TileSize}" };
        for (var i = 0; i < points.Count; i++)
            output.Add($"point={i} {points[i].X},{points[i].Y} [{string.Join(',', map.QueryPoint(points[i]))}]");
        for (var i = 0; i < rectangles.Count; i++)
        {
            var buckets = map.QueryRect(rectangles[i])
                .Select(bucket => string.Join(',', bucket.Order()))
                .Order(StringComparer.Ordinal);
            output.Add($"rect={i} [{string.Join('/', buckets)}]");
        }

        var large = new TileMap<int>(513, 385, 16);
        var largeRectangles = new List<BoundingRect>();
        for (var i = 0; i < 48; i++)
        {
            var rect = BoundingRect.NewXYWH(rng.Range(-24, 550), rng.Range(-24, 420), rng.Range(1, 70), rng.Range(1, 55));
            large.AddRect(rect, 2000 + i);
            largeRectangles.Add(rect);
        }
        var largePoints = new List<PointI32>();
        for (var i = 0; i < 80; i++)
        {
            var point = new PointI32(rng.Range(-24, 550), rng.Range(-24, 420));
            large.AddPoint(point, 3000 + i);
            largePoints.Add(point);
        }
        output.Add($"large-grid={large.Columns}x{large.Rows} size={large.TileSize}");
        for (var i = 0; i < largePoints.Count; i++)
            output.Add($"large-point={i} {largePoints[i].X},{largePoints[i].Y} [{string.Join(',', large.QueryPoint(largePoints[i]))}]");
        for (var i = 0; i < largeRectangles.Count; i++)
        {
            var buckets = large.QueryRect(largeRectangles[i])
                .Select(bucket => string.Join(',', bucket.Order()))
                .Order(StringComparer.Ordinal);
            output.Add($"large-rect={i} [{string.Join('/', buckets)}]");
        }

        var million = new TileMap<int>(1000, 1000, 1);
        million.AddPoint(new(100, 100), 1);
        million.AddPoint(new(500, 500), 2);
        million.AddPoint(new(1001, 1001), 3);
        var perimeter = BoundingRect.NewXYWH(100, 100, 800, 800);
        million.AddRect(perimeter, 7);
        output.Add($"million-grid={million.Columns}x{million.Rows} buckets={(long)million.Columns * million.Rows}");
        foreach (var (name, point) in new[]
        {
            ("top-left", new PointI32(100, 100)),
            ("center", new PointI32(500, 500)),
            ("bottom-right-clamped", new PointI32(999, 999)),
            ("outside-clamped", new PointI32(2000, 2000))
        })
            output.Add($"million-point={name} [{string.Join(',', million.QueryPoint(point))}]");
        var boundaryBuckets = million.QueryRect(perimeter)
            .Select(bucket => string.Join(',', bucket.Order()))
            .Order(StringComparer.Ordinal);
        var materializedBoundaryBuckets = boundaryBuckets.ToArray();
        output.Add($"million-perimeter-count={materializedBoundaryBuckets.Length} [{string.Join('/', materializedBoundaryBuckets)}]");

        var twoMillion = new TileMap<int>(2048, 1024, 1);
        foreach (var (name, point, value) in new[]
        {
            ("top-left", new PointI32(0, 0), 11),
            ("center", new PointI32(1024, 512), 12),
            ("bottom-right", new PointI32(2047, 1023), 13),
            ("outside-clamped", new PointI32(3000, 2000), 14),
        })
        {
            twoMillion.AddPoint(point, value);
            output.Add($"two-million-point={name} [{string.Join(',', twoMillion.QueryPoint(point))}]");
        }
        var mediumPerimeter = BoundingRect.NewXYWH(200, 100, 100, 80);
        twoMillion.AddRect(mediumPerimeter, 15);
        var mediumBoundary = twoMillion.QueryRect(mediumPerimeter)
            .Select(bucket => string.Join(',', bucket.Order()))
            .Order(StringComparer.Ordinal).ToArray();
        output.Add($"two-million-grid={twoMillion.Columns}x{twoMillion.Rows} buckets={(long)twoMillion.Columns * twoMillion.Rows}");
        output.Add($"two-million-perimeter-count={mediumBoundary.Length} [{string.Join('/', mediumBoundary)}]");

        var overTwoMillion = new TileMap<int>(2049, 1024, 1);
        overTwoMillion.AddPoint(new(2048, 1023), 17);
        overTwoMillion.AddPoint(new(3000, 2000), 18);
        var largePerimeter = BoundingRect.NewXYWH(2045, 1020, 4, 3);
        overTwoMillion.AddRect(largePerimeter, 19);
        var largeBoundary = overTwoMillion.QueryRect(largePerimeter)
            .Select(bucket => string.Join(',', bucket.Order()))
            .Order(StringComparer.Ordinal).ToArray();
        output.Add($"over-two-million-grid={overTwoMillion.Columns}x{overTwoMillion.Rows} buckets={(long)overTwoMillion.Columns * overTwoMillion.Rows}");
        output.Add($"over-two-million-last [{string.Join(',', overTwoMillion.QueryPoint(new(2048, 1023)))}]");
        output.Add($"over-two-million-outside [{string.Join(',', overTwoMillion.QueryPoint(new(3000, 2000)))}]");
        output.Add($"over-two-million-perimeter-count={largeBoundary.Length} [{string.Join('/', largeBoundary)}]");

        var fourMillion = new TileMap<int>(4096, 1024, 1);
        fourMillion.AddPoint(new(4095, 1023), 21);
        fourMillion.AddPoint(new(5000, 2000), 22);
        var edgeRect = BoundingRect.NewXYWH(4093, 1020, 3, 3);
        fourMillion.AddRect(edgeRect, 23);
        output.Add($"four-million-grid={fourMillion.Columns}x{fourMillion.Rows} buckets={(long)fourMillion.Columns * fourMillion.Rows}");
        output.Add($"four-million-last [{string.Join(',', fourMillion.QueryPoint(new(4095, 1023)))}]");
        output.Add($"four-million-outside [{string.Join(',', fourMillion.QueryPoint(new(5000, 2000)))}]");
        var largestBoundary = fourMillion.QueryRect(edgeRect)
            .Select(bucket => string.Join(',', bucket.Order()))
            .Order(StringComparer.Ordinal).ToArray();
        output.Add($"four-million-perimeter-count={largestBoundary.Length} [{string.Join('/', largestBoundary)}]");

        var justOverFourMillion = new TileMap<int>(4097, 1024, 1);
        justOverFourMillion.AddPoint(new(4096, 1023), 31);
        justOverFourMillion.AddPoint(new(5000, 2000), 32);
        var lastRect = BoundingRect.NewXYWH(4094, 1021, 3, 3);
        justOverFourMillion.AddRect(lastRect, 33);
        output.Add($"just-over-four-million-grid={justOverFourMillion.Columns}x{justOverFourMillion.Rows} buckets={(long)justOverFourMillion.Columns * justOverFourMillion.Rows}");
        output.Add($"just-over-four-million-last [{string.Join(',', justOverFourMillion.QueryPoint(new(4096, 1023)))}]");
        output.Add($"just-over-four-million-outside [{string.Join(',', justOverFourMillion.QueryPoint(new(5000, 2000)))}]");
        var justOverMillionBoundary = justOverFourMillion.QueryRect(lastRect)
            .Select(bucket => string.Join(',', bucket.Order()))
            .Order(StringComparer.Ordinal).ToArray();
        output.Add($"just-over-four-million-perimeter-count={justOverMillionBoundary.Length} [{string.Join('/', justOverMillionBoundary)}]");

        var actual = string.Join("\n", output) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "TileMap", "tile-map-full-output.snap")).Replace("\r\n", "\n");
        var expectedLines = fixture.Split('\n');
        var actualLines = actual.Split('\n');
        var firstDifference = Enumerable.Range(0, Math.Min(expectedLines.Length, actualLines.Length))
            .FirstOrDefault(index => expectedLines[index] != actualLines[index]);
        Assert.True(fixture == actual, $"TileMap output differs at line {firstDifference + 1}: Rust [{expectedLines[firstDifference]}], .NET [{actualLines[firstDifference]}]");
    }

    private sealed class Lcg(ulong seed)
    {
        private ulong _state = seed ^ 0x9E3779B97F4A7C15;
        private ulong Next()
        {
            _state = unchecked(_state * 6364136223846793005 + 1442695040888963407);
            return _state;
        }
        public int Range(int low, int high) => low + (int)(Next() % (uint)(high - low));
    }
}
