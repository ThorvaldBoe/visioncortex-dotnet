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
}
