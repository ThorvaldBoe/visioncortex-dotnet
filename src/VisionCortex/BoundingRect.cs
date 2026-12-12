namespace VisionCortex;

/// <summary>Integer rectangle with exclusive right and bottom edges.</summary>
public record struct BoundingRect(int Left, int Top, int Right, int Bottom) : IBounded
{
    public int Width => checked(Right - Left);
    public int Height => checked(Bottom - Top);
    public int Area => checked(Width * Height);
    public bool IsEmpty => Width == 0 && Height == 0;
    public PointI32 TopLeft => new(Left, Top);
    public PointI32 TopRight => new(Right, Top);
    public PointI32 BottomLeft => new(Left, Bottom);
    public PointI32 BottomRight => new(Right, Bottom);
    public PointI32 LeftTop => TopLeft;
    public PointI32 RightBottom => BottomRight;
    public PointI32 Center => new(unchecked(Left + Right) >> 1, unchecked(Top + Bottom) >> 1);
    public int SquaredDistance(BoundingRect other)
    {
        var dx = (long)Center.X - other.Center.X;
        var dy = (long)Center.Y - other.Center.Y;
        return unchecked((int)(dx * dx + dy * dy));
    }
    public double AspectRatio => (double)Math.Max(Width, Height) / Math.Min(Width, Height);
    public int AspectRatioDoubled => unchecked(2 * Math.Max(Width, Height) / Math.Min(Width, Height));

    public static BoundingRect NewXYWH(int x, int y, int width, int height) =>
        new(x, y, checked(x + width), checked(y + height));

    public void AddXY(int x, int y)
    {
        if (IsEmpty) { Left = x; Right = checked(x + 1); Top = y; Bottom = checked(y + 1); return; }
        if (x < Left) Left = x; else if (checked(x + 1) > Right) Right = checked(x + 1);
        if (y < Top) Top = y; else if (checked(y + 1) > Bottom) Bottom = checked(y + 1);
    }

    public void Merge(BoundingRect other)
    {
        if (other.IsEmpty) return;
        if (IsEmpty) { this = other; return; }
        Left = Math.Min(Left, other.Left); Right = Math.Max(Right, other.Right);
        Top = Math.Min(Top, other.Top); Bottom = Math.Max(Bottom, other.Bottom);
    }

    public void Clear() => this = default;
    public bool Hit(BoundingRect other) => !(other.Left > Right || other.Right < Left || other.Top > Bottom || other.Bottom < Top);
    public bool Intersect(BoundingRect other)
    {
        var overlap = Hit(other);
        var thisContains = Left <= other.Left && Right >= other.Right && Top <= other.Top && Bottom >= other.Bottom;
        var otherContains = other.Left <= Left && other.Right >= Right && other.Top <= Top && other.Bottom >= Bottom;
        return overlap && !thisContains && !otherContains;
    }
    public bool Contains(BoundingRect other) => Left <= other.Left && Right >= other.Right && Top <= other.Top && Bottom >= other.Bottom;
    public void Clip(BoundingRect other)
    {
        if (Left < other.Left) Left = other.Left;
        if (Top < other.Top) Top = other.Top;
        if (Right > other.Right) Right = other.Right;
        if (Bottom > other.Bottom) Bottom = other.Bottom;
    }
    public BoundingRect Squared()
    {
        var size = Math.Max(Width, Height);
        return NewXYWH(Left - ((size - Width) >> 1), Top - ((size - Height) >> 1), size, size);
    }
    public void Translate(PointI32 offset)
    {
        Left = checked(Left + offset.X); Right = checked(Right + offset.X);
        Top = checked(Top + offset.Y); Bottom = checked(Bottom + offset.Y);
    }
    public BoundingRect ExpandXY(int expandX, int expandY) => BoundingRectHelpers.Expand(this, expandX, expandY);
    public bool HavePointInside(PointI32 p) => Left < p.X && p.X < Right && Top < p.Y && p.Y < Bottom;
    public bool HavePointOnBoundary(PointI32 p, uint tolerance = 0)
    {
        var t = (long)tolerance;
        return (p.X == Left || p.X == Right) && Top - t <= p.Y && p.Y <= Bottom + t
            || (p.Y == Top || p.Y == Bottom) && Left - t <= p.X && p.X <= Right + t;
    }
    public bool HavePointOnBoundaryOrInside(PointI32 p, uint tolerance = 0) => HavePointOnBoundary(p, tolerance) || HavePointInside(p);

    public PointI32 ClosestPointInside(PointI32 p)
    {
        if (!HavePointOnBoundary(p) || (long)Width * Height <= 1) throw new ArgumentException("Point must be on the boundary of a rectangle with area greater than one.", nameof(p));
        return new(p.X + (p.X == Left ? 1 : p.X == Right ? -1 : 0), p.Y + (p.Y == Top ? 1 : p.Y == Bottom ? -1 : 0));
    }

    public PointI32 ClosestPointOutside(PointI32 p)
    {
        if (!HavePointOnBoundary(p)) throw new ArgumentException("Point must be on the rectangle boundary.", nameof(p));
        return new(p.X + (p.X == Left ? -1 : p.X == Right ? 1 : 0), p.Y + (p.Y == Top ? -1 : p.Y == Bottom ? 1 : 0));
    }

    public IReadOnlyList<PointI32> BoundaryPointsFrom(PointI32 p, bool clockwise)
    {
        if (!HavePointOnBoundary(p)) throw new ArgumentException("Point must be on the rectangle boundary.", nameof(p));
        var points = new List<PointI32>();
        for (var x = Left; x <= Right; x++) points.Add(new(x, Top));
        for (var y = Top + 1; y <= Bottom; y++) points.Add(new(Right, y));
        for (var x = Right - 1; x >= Left; x--) points.Add(new(x, Bottom));
        for (var y = Bottom - 1; y > Top; y--) points.Add(new(Left, y));
        var start = points.IndexOf(p);
        if (start < 0) throw new ArgumentException("Point must be on the rectangle boundary.", nameof(p));
        var ordered = new PointI32[points.Count];
        for (var i = 0; i < points.Count; i++)
        {
            var index = clockwise ? (start + i) % points.Count : (start - i + points.Count) % points.Count;
            ordered[i] = points[index];
        }
        return ordered;
    }

    BoundingRect IBounded.Bound => this;
}
