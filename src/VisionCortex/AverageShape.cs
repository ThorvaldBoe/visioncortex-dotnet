namespace VisionCortex;

/// <summary>Incremental morph between two binary shapes, ported from VisionCortex 0.9.3.</summary>
public sealed class AverageShape
{
    private BinaryImage _from = new(0, 0);
    private BinaryImage _to = new(0, 0);
    private BinaryImage _morph = new(0, 0);
    private List<PointI32> _boundary = [];
    private uint _counter;
    private uint _stopAt;

    public static BinaryImage? AverageShapeBetween(BinaryImage a, BinaryImage b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);
        var processor = new AverageShape();
        if (!processor.Init(a, b)) return null;
        while (!processor.Tick()) { }
        return processor.Result();
    }

    public void InitCircleSquare()
    {
        const int size = 128;
        const int radius = 50;
        const int center = size >> 1;
        var circle = new BinaryImage(size, size);
        var square = new BinaryImage(size, size);
        for (var y = -radius; y < radius; y++)
        for (var x = -radius; x < radius; x++)
        {
            if ((int)Math.Sqrt((long)x * x + (long)y * y) < radius)
                circle.SetPixel(center + x, center + y, true);
            square.SetPixel(center + x, center + y, true);
        }
        Init(circle, square);
    }

    /// <summary>Initializes the target as union and the seed as intersection.</summary>
    public bool Init(BinaryImage from, BinaryImage to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        _from = from.Intersect(to);
        _to = from.Union(to);
        var fromClusters = _from.ToClusters(false);
        var toClusters = _to.ToClusters(false);
        Reset();
        return fromClusters.Count == toClusters.Count;
    }

    public void Reset()
    {
        _morph = _from.Clone();
        _boundary = Shape.ImageBoundaryList(_morph);
        _counter = 0;
    }

    /// <returns>true when the morph reaches its stop count or no pixels change.</returns>
    public bool Tick()
    {
        uint diff = 0;
        var nextBoundary = new List<PointI32>();
        foreach (var point in _boundary)
        {
            var set = false;
            ReadOnlySpan<PointI32> offsets = [new(0, -1), new(1, 0), new(0, 1), new(-1, 0)];
            foreach (var offset in offsets)
            {
                var x = point.X + offset.X;
                var y = point.Y + offset.Y;
                if (_morph.GetPixelSafe(x, y) || !_to.GetPixelSafe(x, y)) continue;
                _morph.SetPixelSafe(x, y, true);
                diff++;
                set = true;
                nextBoundary.Add(new(x, y));
            }
            if (!set) nextBoundary.Add(point);
        }
        _boundary = nextBoundary;
        _counter = checked(_counter + 1);
        if (_counter == _stopAt) return true;
        return diff == 0;
    }

    public BinaryImage Result()
    {
        _stopAt = _counter >> 1;
        Reset();
        while (!Tick()) { }
        return _morph;
    }
}
