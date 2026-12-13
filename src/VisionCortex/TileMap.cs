namespace VisionCortex;

/// <summary>Two dimensional bucket index matching VisionCortex tile-edge queries.</summary>
public sealed class TileMap<T>
{
    private readonly List<T>[] _tiles;
    public int TileSize { get; }
    public int Columns { get; }
    public int Rows { get; }
    public TileMap(int width, int height) : this(width, height, Math.Max(width, height) / 10) { }
    public TileMap(int width, int height, int tileSize)
    {
        if (tileSize <= 0) throw new ArgumentOutOfRangeException(nameof(tileSize), "tile_size must be positive");
        TileSize = tileSize;
        Columns = RustArithmetic.SubtractI32(RustArithmetic.AddI32(width, tileSize), 1) / tileSize;
        Rows = RustArithmetic.SubtractI32(RustArithmetic.AddI32(height, tileSize), 1) / tileSize;
        _tiles = Enumerable.Range(0, RustArithmetic.MultiplyI32(Columns, Rows)).Select(_ => new List<T>()).ToArray();
    }
    public void AddPoint(PointI32 point, T value) { var (x,y) = TileCoords(point); _tiles[Index(x,y)].Add(value); }
    public IReadOnlyList<T> QueryPoint(PointI32 point) { var (x,y) = TileCoords(point); return _tiles[Index(x,y)]; }
    public void AddRect(BoundingRect rect, T value)
    {
        foreach (var index in PerimeterTileIndices(rect)) _tiles[index].Add(value);
    }
    public IReadOnlyList<IReadOnlyList<T>> QueryRect(BoundingRect rect) => PerimeterTileIndices(rect)
        .Select(i => (IReadOnlyList<T>)_tiles[i]).Where(bucket => bucket.Count > 0).ToArray();
    private HashSet<int> PerimeterTileIndices(BoundingRect rect)
    {
        if (Columns == 0 || Rows == 0) throw new InvalidOperationException("Tile map has no tiles.");
        var x0 = Math.Clamp(rect.Left / TileSize, 0, Columns-1); var x1 = Math.Clamp(rect.Right / TileSize, 0, Columns-1);
        var y0 = Math.Clamp(rect.Top / TileSize, 0, Rows-1); var y1 = Math.Clamp(rect.Bottom / TileSize, 0, Rows-1);
        var seen = new HashSet<int>();
        for (var x=x0; x<=x1; x++) { seen.Add(Index(x,y0)); seen.Add(Index(x,y1)); }
        for (var y=y0; y<=y1; y++) { seen.Add(Index(x0,y)); seen.Add(Index(x1,y)); }
        return seen;
    }
    private (int X,int Y) TileCoords(PointI32 p)
    {
        if (Columns == 0 || Rows == 0) throw new InvalidOperationException("Tile map has no tiles.");
        return (Math.Clamp(p.X / TileSize, 0, Columns-1), Math.Clamp(p.Y / TileSize, 0, Rows-1));
    }
    private int Index(int x, int y) => checked(y * Columns + x);
}
