namespace VisionCortex;

public enum PathSimplifyMode { None, Polygon, Spline }

/// <summary>Integer polyline with the open/closed and SVG rules used by VisionCortex 0.9.3.</summary>
public sealed partial class PathI32
{
    public List<PointI32> Path { get; }
    public PathI32() : this([]) { }
    public PathI32(IEnumerable<PointI32> points) => Path = [.. points];
    public int Count => Path.Count;
    public bool IsEmpty => Path.Count == 0;
    public PointI32 this[int index] { get => Path[index]; set => Path[index] = value; }
    public void Add(PointI32 point) => Path.Add(point);
    public PointI32? Pop() { if (Path.Count == 0) return null; var p = Path[^1]; Path.RemoveAt(Path.Count - 1); return p; }
    public PathI32 ToOpen() => Path.Count == 0 || Path[0] != Path[^1] ? new(Path) : new(Path.Take(Path.Count - 1));
    public PathI32 ToClosed() => Path.Count == 0 || Path[0] == Path[^1] ? new(Path) : new(Path.Append(Path[0]));
    public void Offset(PointI32 offset) { for (var i = 0; i < Path.Count; i++) Path[i] = new(checked(Path[i].X + offset.X), checked(Path[i].Y + offset.Y)); }
    public PathF64 ToPathF64() => new(Path.Select(static p => new PointF64(p.X, p.Y)));
    public PathF64 Smooth(double cornerThreshold,double outsetRatio,double segmentLength,int maxIterations)
    {
        if(maxIterations<=0)throw new ArgumentOutOfRangeException(nameof(maxIterations),"At least one smoothing iteration is required.");
        var corners=SubdivideSmooth.FindCorners(this,cornerThreshold,true);var path=ToPathF64();
        for(var i=0;i<maxIterations;i++)
        {
            var result=SubdivideSmooth.SubdivideKeepCorners(path,corners,outsetRatio,segmentLength,true);
            path=result.Path;corners=result.Corners;if(result.Done)break;
        }
        return path;
    }

    public string ToSvgString(bool close, PointI32 offset = default)
    {
        if (Path.Count == 0) return string.Empty;
        static string Point(PointI32 p) => $"{p.X},{p.Y}";
        var count = Math.Max(0, Path.Count - (close ? 2 : 1));
        var parts = new List<string> { $"M{Point(new(checked(Path[0].X + offset.X), checked(Path[0].Y + offset.Y)))} " };
        for (var i = 1; i <= count; i++) parts.Add($"L{Point(new(checked(Path[i].X + offset.X), checked(Path[i].Y + offset.Y)))} ");
        if (close) parts.Add("Z ");
        return string.Concat(parts);
    }

    public static PathI32 ImageToPath(BinaryImage image, bool clockwise, PathSimplifyMode mode = PathSimplifyMode.None)
    {
        var (_, start, _) = Shape.ImageBoundaryAndPositionLength(image);
        if (start is null) return new();
        var path = new PathI32(new PathWalker(image, start.Value, clockwise));
        return mode == PathSimplifyMode.Polygon ? path.Simplify(clockwise) : path;
    }

    public PathI32 Simplify(bool clockwise)
    {
        // Faithful two-pass simplifier from path/simplify.rs.
        if (Path.Count == 0) return new();
        var points = new List<PointI32>();
        int Length(PointI32 a, PointI32 b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
        for (var i = 0; i < Path.Count; i++)
        {
            var j = (i + 1) % Path.Count; var h = i > 0 ? i - 1 : Path.Count - 1;
            var keep = i == 0 || i == Path.Count - 1 || Length(Path[i], Path[h]) != 1 && Length(Path[i], Path[j]) != 1;
            if (!keep)
            {
                var a = Path[h]; var b = Path[i]; var c = Path[j];
                var area = (long)(b.X - a.X) * (c.Y - a.Y) - (long)(b.Y - a.Y) * (c.X - a.X);
                keep = area != 0 && (area > 0) == clockwise;
            }
            if (keep) points.Add(Path[i]);
        }
        var result = new List<PointI32>();
        var last = 0;
        double Penalty(PointI32 a, PointI32 b, PointI32 c)
        {
            var dx = (double)a.X - b.X; var dy = (double)a.Y - b.Y; var l1 = Math.Sqrt(dx * dx + dy * dy);
            dx = (double)b.X - c.X; dy = (double)b.Y - c.Y; var l2 = Math.Sqrt(dx * dx + dy * dy);
            dx = (double)c.X - a.X; dy = (double)c.Y - a.Y; var l3 = Math.Sqrt(dx * dx + dy * dy);
            var s = (l1 + l2 + l3) / 2; var area = Math.Sqrt(s * (s-l1) * (s-l2) * (s-l3));
            return area * area / l3;
        }
        for (var i = 0; i < points.Count; i++)
        {
            if (i == 0) result.Add(points[i]);
            else if (i != last + 1 && Enumerable.Range(last + 1, i - last - 1).Select(k => Penalty(points[last], points[k], points[i])).DefaultIfEmpty(0).Max() >= 1.0)
            { last = i - 1; result.Add(points[i - 1]); }
            if (i == points.Count - 1) result.Add(points[i]);
        }
        return new(result);
    }
}

public sealed partial class PathF64
{
    public List<PointF64> Path { get; }
    public PathF64() : this([]) { }
    public PathF64(IEnumerable<PointF64> points) => Path = [.. points];
    public int Count => Path.Count;
    public PointF64 this[int index] => Path[index];
    public void Add(PointF64 point) => Path.Add(point);
    public PathF64 ToOpen() => Path.Count == 0 || Path[0] != Path[^1] ? new(Path) : new(Path.Take(Path.Count - 1));
    public PathF64 ToClosed() => Path.Count == 0 || Path[0] == Path[^1] ? new(Path) : new(Path.Append(Path[0]));
    public void Offset(PointF64 offset) { for (var i = 0; i < Path.Count; i++) Path[i] = new(Path[i].X + offset.X, Path[i].Y + offset.Y); }
    public PathF64 Smooth(double cornerThreshold,double outsetRatio,double segmentLength,int maxIterations)
    {
        if(maxIterations<=0)throw new ArgumentOutOfRangeException(nameof(maxIterations),"At least one smoothing iteration is required.");
        var corners=SubdivideSmooth.FindCorners(this,cornerThreshold,true);var path=new PathF64();
        for(var i=0;i<maxIterations;i++)
        {
            // Keep the source 0.9.3 receiver behavior: subdivision reads `self` each pass.
            var result=SubdivideSmooth.SubdivideKeepCorners(this,corners,outsetRatio,segmentLength,true);
            path=result.Path;corners=result.Corners;if(result.Done)break;
        }
        return path;
    }
    public string ToSvgString(bool close, PointF64 offset = default, int? precision = null)
    {
        if (Path.Count == 0) return string.Empty;
        string F(double v) => precision is null ? v.ToString("G", System.Globalization.CultureInfo.InvariantCulture) : v.ToString("F" + precision.Value, System.Globalization.CultureInfo.InvariantCulture).TrimEnd('0').TrimEnd('.');
        string P(PointF64 p) => $"{F(p.X)},{F(p.Y)}";
        var count = Math.Max(0, Path.Count - (close ? 2 : 1));
        var s = $"M{P(new(Path[0].X + offset.X, Path[0].Y + offset.Y))} ";
        for (var i = 1; i <= count; i++) s += $"L{P(new(Path[i].X + offset.X, Path[i].Y + offset.Y))} ";
        return close ? s + "Z " : s;
    }
}

public abstract record CompoundPathElement
{
    private CompoundPathElement() { }
    public sealed record IntegerPath(PathI32 Value) : CompoundPathElement;
    public sealed record FloatPath(PathF64 Value) : CompoundPathElement;
    public sealed record SplinePath(Spline Value) : CompoundPathElement;
}

/// <summary>Ordered closed paths representing an outer boundary and any holes.</summary>
public sealed class CompoundPath
{
    public List<CompoundPathElement> Paths { get; } = [];
    public bool IsEmpty => Paths.Count == 0;
    public void AddPathI32(PathI32 path) => Paths.Add(new CompoundPathElement.IntegerPath(path));
    public void AddPathF64(PathF64 path) => Paths.Add(new CompoundPathElement.FloatPath(path));
    public void AddSpline(Spline spline) => Paths.Add(new CompoundPathElement.SplinePath(spline));
    public void Append(CompoundPath other) => Paths.AddRange(other.Paths);
    public void RemoveHoles() { if (Paths.Count > 1) Paths.RemoveRange(1, Paths.Count - 1); }
    public CompoundPath Reduce(double tolerance)
    {
        var result=new CompoundPath();
        foreach(var path in Paths)
        {
            switch(path)
            {
                case CompoundPathElement.IntegerPath p:
                    if(p.Value.Reduce(tolerance) is { } i)result.AddPathI32(i);
                    break;
                case CompoundPathElement.FloatPath p:
                    if(p.Value.Reduce(tolerance) is { } f)result.AddPathF64(f);
                    break;
                case CompoundPathElement.SplinePath:
                    throw new NotSupportedException("VisionCortex 0.9.3 does not implement reducing spline elements.");
            }
        }
        return result;
    }
    public CompoundPath Smooth(double cornerThreshold,double outsetRatio,double segmentLength)
    {
        var result=new CompoundPath();
        foreach(var path in Paths)switch(path)
        {
            case CompoundPathElement.IntegerPath p:result.AddPathF64(p.Value.Smooth(cornerThreshold,outsetRatio,segmentLength,10));break;
            case CompoundPathElement.FloatPath p:result.AddPathF64(p.Value.Smooth(cornerThreshold,outsetRatio,segmentLength,10));break;
            case CompoundPathElement.SplinePath:throw new NotSupportedException("VisionCortex 0.9.3 does not implement smoothing spline elements.");
        }
        return result;
    }
    public (string Svg, PointF64 Offset) ToSvgString(bool close, PointF64 offset = default, int? precision = null)
    {
        PointF64 origin = default;
        if (Paths.Count > 0)
        {
            origin = Paths[0] switch
            {
                CompoundPathElement.IntegerPath p when p.Value.Count > 0 => new(-p.Value[0].X, -p.Value[0].Y),
                CompoundPathElement.FloatPath p when p.Value.Count > 0 => new(-p.Value[0].X, -p.Value[0].Y),
                CompoundPathElement.SplinePath p when p.Value.Points.Count > 0 => new(-p.Value.Points[0].X, -p.Value.Points[0].Y),
                _ => default,
            };
        }
        var svg = string.Concat(Paths.Select(p => p switch
        {
            CompoundPathElement.IntegerPath v => v.Value.ToSvgString(close, new((int)origin.X, (int)origin.Y)),
            CompoundPathElement.FloatPath v => v.Value.ToSvgString(close, origin, precision),
            CompoundPathElement.SplinePath v => v.Value.ToSvgString(close, origin, precision),
            _ => string.Empty,
        }));
        return (svg, new(offset.X - origin.X, offset.Y - origin.Y));
    }
}

/// <summary>Four-direction boundary walker with upstream run-endpoint selection.</summary>
public sealed class PathWalker : IEnumerable<PointI32>
{
    private readonly BinaryImage _image; private readonly PointI32 _start; private readonly bool _clockwise;
    public PathWalker(BinaryImage image, PointI32 start, bool clockwise) { _image = image; _start = start; _clockwise = clockwise; }
    public static PointI32 DirVec(uint dir) => dir switch { 0 => new(0,-1), 1 => new(1,-1), 2 => new(1,0), 3 => new(1,1), 4 => new(0,1), 5 => new(-1,1), 6 => new(-1,0), 7 => new(-1,-1), _ => throw new ArgumentOutOfRangeException(nameof(dir)) };
    public static PointI32 AheadOf(PointI32 p, uint dir) { var v = DirVec(dir); return new(checked(p.X+v.X), checked(p.Y+v.Y)); }
    public static (PointI32 A, PointI32 B) SideVecs(uint dir) => dir switch { 0 => (new(-1,-1),new(0,-1)), 2 => (new(0,0),new(0,-1)), 4 => (new(-1,0),new(0,0)), 6 => (new(-1,0),new(-1,-1)), _ => throw new ArgumentOutOfRangeException(nameof(dir)) };
    public uint CountNeighboursFor(PointI32 at) => (uint)Enumerable.Range(0, 4).Count(i => _image.GetPixelAtSafe(AheadOf(at, (uint)(i*2))));
    public IEnumerator<PointI32> GetEnumerator()
    {
        var curr = _start; var prev = _start; var prevPrev = _start; uint length = 0;
        yield return _start;
        while (true)
        {
            if (curr == _start && length > 0) yield break;
            var chosen = -1; var dir = -1;
            var candidates = _clockwise ? new[] {0,2,4,6} : new[] {6,4,2,0};
            foreach (var k in candidates)
            {
                var ahead = AheadOf(curr, (uint)k);
                if (ahead == prev || ahead == prevPrev) continue;
                var (a,b) = SideVecs((uint)k);
                if (_image.GetPixelSafe(curr.X+a.X,curr.Y+a.Y) != _image.GetPixelSafe(curr.X+b.X,curr.Y+b.Y))
                { if (dir != -1 && dir != k) break; chosen = k; dir = k; prevPrev = prev; prev = curr; curr = ahead; length++; }
            }
            if (chosen == -1) throw new InvalidOperationException("no way to go?");
            if (length > 1_000_000) throw new InvalidOperationException("STUCK: shape should be broken down first without diagonally connected component");
            yield return curr;
        }
    }
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Clockwise square spiral beginning at the center of an N by N region.</summary>
public sealed class SpiralWalker : IEnumerable<PointI32>
{
    private readonly int _size;
    public SpiralWalker(int size) { ArgumentOutOfRangeException.ThrowIfNegative(size); _size = size; }
    public IEnumerator<PointI32> GetEnumerator()
    {
        var area = checked(_size * _size);
        var x = (_size >> 1) - 1; var y = (_size >> 1) - 1;
        var gx = 1; var gy = 0; var square = 1; var count = 0; var dir = 0; var step = 0;
        while (step < area)
        {
            if (area == 1) { step++; yield return new(0, 0); continue; }
            var point = new PointI32(x, y);
            x += gx; y += gy; count++;
            if (count >= square)
            {
                count = 0; dir = (dir + 1) & 3;
                if ((dir & 1) == 0) square++;
                (gx, gy) = dir switch { 0 => (1,0), 1 => (0,1), 2 => (-1,0), _ => (0,-1) };
            }
            step++;
            yield return point;
        }
    }
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
