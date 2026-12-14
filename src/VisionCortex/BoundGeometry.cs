namespace VisionCortex;

/// <summary>Provides the integer rectangle that encloses a value.</summary>
public interface IBounded
{
    BoundingRect Bound { get; }
}

/// <summary>Floating-point rectangle used to collect spline and transformed bounds.</summary>
public record struct BoundingRectF64(PointF64 LeftTop, PointF64 RightBottom) : IBounded
{
    public static BoundingRectF64 Empty => new(
        new(double.MaxValue, double.MaxValue),
        new(double.MinValue, double.MinValue));

    public static BoundingRectF64 New(PointF64 leftTop, PointF64 rightBottom) => new(leftTop, rightBottom);
    public static BoundingRectF64 NewXYWH(double x, double y, double width, double height) =>
        new(new(x, y), new(x + width, y + height));
    public static BoundingRectF64 NewXYWH(PointF64 xy, PointF64 wh) => new(xy, xy + wh);
    public bool IsEmpty => LeftTop.X == double.MaxValue && LeftTop.Y == double.MaxValue &&
        RightBottom.X == double.MinValue && RightBottom.Y == double.MinValue;
    public double Width => RightBottom.X - LeftTop.X;
    public double Height => RightBottom.Y - LeftTop.Y;
    public PointF64 RightTop => new(RightBottom.X, LeftTop.Y);
    public PointF64 LeftBottom => new(LeftTop.X, RightBottom.Y);

    public void Merge(BoundingRectF64 other)
    {
        if (other.IsEmpty) return;
        if (IsEmpty) { this = other; return; }
        LeftTop = new(Math.Min(LeftTop.X, other.LeftTop.X), Math.Min(LeftTop.Y, other.LeftTop.Y));
        RightBottom = new(Math.Max(RightBottom.X, other.RightBottom.X), Math.Max(RightBottom.Y, other.RightBottom.Y));
    }

    public void AddPoint(PointF64 point)
    {
        LeftTop = new(Math.Min(LeftTop.X, point.X), Math.Min(LeftTop.Y, point.Y));
        RightBottom = new(Math.Max(RightBottom.X, point.X), Math.Max(RightBottom.Y, point.Y));
    }

    public BoundingRect ToRect() => new(
        RustFloatToInt32(Math.Floor(LeftTop.X)), RustFloatToInt32(Math.Floor(LeftTop.Y)),
        RustFloatToInt32(Math.Ceiling(RightBottom.X)), RustFloatToInt32(Math.Ceiling(RightBottom.Y)));

    private static int RustFloatToInt32(double value) =>
        double.IsNaN(value) ? 0 :
        value <= int.MinValue ? int.MinValue :
        value >= int.MaxValue ? int.MaxValue :
        (int)value;

    BoundingRect IBounded.Bound => ToRect();
}

public readonly record struct BoundStat(int AverageArea, int AverageWidth, int AverageHeight, int MinWidth, int MinHeight)
{
    public static BoundStat Calculate<T>(IReadOnlyList<T> items) where T : IBounded
    {
        ArgumentNullException.ThrowIfNull(items);
        var area = 0; var width = 0; var height = 0;
        var minWidth = int.MaxValue;
        var minHeight = int.MaxValue;
        foreach (var item in items)
        {
            var bound = item.Bound;
            var w = bound.Width;
            var h = bound.Height;
            area = RustArithmetic.AddI32(area, RustArithmetic.MultiplyI32(w, h));
            width = RustArithmetic.AddI32(width, w);
            height = RustArithmetic.AddI32(height, h);
            minWidth = Math.Min(minWidth, w);
            minHeight = Math.Min(minHeight, h);
        }
        // Rust's integer division by zero panics for an empty slice.
        if (items.Count == 0) throw new DivideByZeroException();
        return new(area / items.Count, width / items.Count, height / items.Count, minWidth, minHeight);
    }
}

public static class BoundingRectHelpers
{
    public static int AverageWidth<T>(IReadOnlyList<T> items) where T : IBounded => Average(items, static b => b.Width);
    public static int AverageHeight<T>(IReadOnlyList<T> items) where T : IBounded => Average(items, static b => b.Height);

    public static BoundingRect EnclosingBound<T>(IEnumerable<T> items) where T : IBounded
    {
        ArgumentNullException.ThrowIfNull(items);
        var result = default(BoundingRect);
        foreach (var item in items) result.Merge(item.Bound);
        return result;
    }

    public static List<List<T>> MergeExpand<T>(IReadOnlyList<T> items, int expandX, int expandY) where T : IBounded =>
        DisjointSetGrouping.GroupByCachedKey(items, item => Expand(item.Bound, expandX, expandY), static (a, b) => a.Hit(b));

    public static BoundingRect Expand(BoundingRect rect, int expandX, int expandY)
    {
        var left = RustArithmetic.SubtractI32(rect.Left, expandX);
        var top = RustArithmetic.SubtractI32(rect.Top, expandY);
        var width = RustArithmetic.AddI32(rect.Width, RustArithmetic.MultiplyI32(2, expandX));
        var height = RustArithmetic.AddI32(rect.Height, RustArithmetic.MultiplyI32(2, expandY));
        return BoundingRect.NewXYWH(left, top, width, height);
    }

    private static int Average<T>(IReadOnlyList<T> items, Func<BoundingRect, int> selector) where T : IBounded
    {
        ArgumentNullException.ThrowIfNull(items);
        var sum = 0;
        foreach (var item in items) sum = RustArithmetic.AddI32(sum, selector(item.Bound));
        return sum / items.Count;
    }
}
