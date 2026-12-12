namespace VisionCortex;

/// <summary>Integer rectangle with exclusive right and bottom edges.</summary>
public record struct BoundingRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => checked(Right - Left);
    public int Height => checked(Bottom - Top);
    public int Area => checked(Width * Height);
    public bool IsEmpty => Width == 0 && Height == 0;
    public PointI32 TopLeft => new(Left, Top);
    public PointI32 BottomRight => new(Right, Bottom);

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
    public bool HavePointInside(PointI32 p) => Left < p.X && p.X < Right && Top < p.Y && p.Y < Bottom;
    public bool HavePointOnBoundary(PointI32 p, uint tolerance = 0)
    {
        var t = (long)tolerance;
        return (p.X == Left || p.X == Right) && Top - t <= p.Y && p.Y <= Bottom + t
            || (p.Y == Top || p.Y == Bottom) && Left - t <= p.X && p.X <= Right + t;
    }
    public bool HavePointOnBoundaryOrInside(PointI32 p, uint tolerance = 0) => HavePointOnBoundary(p, tolerance) || HavePointInside(p);
}
