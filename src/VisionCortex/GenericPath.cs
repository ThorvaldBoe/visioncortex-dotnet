using System.Numerics;
using System.Text;

namespace VisionCortex;

/// <summary>Generic path container corresponding to VisionCortex 0.9.3's <c>Path&lt;T&gt;</c>.</summary>
public sealed class Path<T> : IReadOnlyList<T>
{
    public List<T> Points { get; }

    public Path() : this([]) { }
    public Path(IEnumerable<T> points) => Points = [.. points];

    public static Path<T> New() => new();
    public static Path<T> FromPoints(IEnumerable<T> points) => new(points);
    public int Count => Points.Count;
    public nuint LengthUSize => (nuint)Points.Count;
    public bool IsEmpty => Points.Count == 0;
    public T this[int index] { get => Points[index]; set => Points[index] = value; }
    public IReadOnlyList<T> this[Range range]
    {
        get
        {
            var (start, length) = range.GetOffsetAndLength(Points.Count);
            return Points.GetRange(start, length);
        }
    }

    public void Add(T point) => Points.Add(point);
    public bool TryPop(out T? point)
    {
        if (Points.Count == 0) { point = default; return false; }
        var index = Points.Count - 1;
        point = Points[index];
        Points.RemoveAt(index);
        return true;
    }

    public Path<T> ToOpen()
    {
        if (Points.Count == 0 || !EqualityComparer<T>.Default.Equals(Points[0], Points[^1])) return new(Points);
        return new(Points.Take(Points.Count - 1));
    }

    public Path<T> ToClosed()
    {
        if (Points.Count == 0 || EqualityComparer<T>.Default.Equals(Points[0], Points[^1])) return new(Points);
        return new(Points.Append(Points[0]));
    }

    public IEnumerator<T> GetEnumerator() => Points.GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Operations available on paths whose elements support point addition.</summary>
public static class GenericPathExtensions
{
    public static void Offset<TPoint>(this Path<TPoint> path, TPoint offset)
        where TPoint : IAdditionOperators<TPoint, TPoint, TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        for (var index = 0; index < path.Points.Count; index++) path.Points[index] += offset;
    }

    public static string ToSvgString<TPoint>(this Path<TPoint> path, bool close, TPoint offset, int? precision = null)
        where TPoint : IToSvgString, IAdditionOperators<TPoint, TPoint, TPoint>
    {
        ArgumentNullException.ThrowIfNull(path);
        var points = path.Points;
        var linesToTake = points.Count - (close ? 2 : 1);
#if DEBUG
        if (linesToTake < 0) throw new OverflowException("Rust usize subtraction overflowed while preparing the SVG path.");
#endif
        var builder = new StringBuilder();
        if (points.Count > 0) builder.Append('M').Append((points[0] + offset).ToSvgString(precision)).Append(' ');
        foreach (var point in points.Skip(1).Take(Math.Max(0, linesToTake)))
            builder.Append('L').Append((point + offset).ToSvgString(precision)).Append(' ');
        if (close) builder.Append("Z ");
        return builder.ToString();
    }

    public static Path<Point2<T>>? Reduce<T>(this Path<Point2<T>> path, double tolerance)
        where T : INumber<T>
    {
        ArgumentNullException.ThrowIfNull(path);
        var points = path.Points;
        if (points.Count == 0) throw new InvalidOperationException("Cannot reduce an empty path.");
        if (points[0] != points[^1]) throw new InvalidOperationException("Closed path required.");

        var corners = new (int Index, Point2<T> Point)[4];
        for (var corner = 0; corner < corners.Length; corner++) corners[corner] = (0, points[0]);
        for (var index = 0; index < points.Count - 1; index++)
        {
            var point = points[index];
            if (point.X < corners[0].Point.X) corners[0] = (index, point);
            if (point.Y <= corners[1].Point.Y) corners[1] = (index, point);
            if (point.X >= corners[2].Point.X) corners[2] = (index, point);
            if (point.Y >= corners[3].Point.Y) corners[3] = (index, point);
        }

        if (Math.Abs(double.CreateChecked(Subtract(corners[0].Point.X, corners[2].Point.X))) < tolerance &&
            Math.Abs(double.CreateChecked(Subtract(corners[1].Point.Y, corners[3].Point.Y))) < tolerance)
            return null;

        Array.Sort(corners, static (left, right) => left.Index.CompareTo(right.Index));
        var sections = new List<Point2<T>>[4];
        sections[0] = points.GetRange(corners[0].Index, corners[1].Index - corners[0].Index + 1);
        sections[1] = points.GetRange(corners[1].Index, corners[2].Index - corners[1].Index + 1);
        sections[2] = points.GetRange(corners[2].Index, corners[3].Index - corners[2].Index + 1);
        sections[3] = [.. points.Skip(corners[3].Index).Take(points.Count - 1 - corners[3].Index), .. points.Take(corners[0].Index + 1)];

        var combined = new List<Point2<T>>();
        for (var sectionIndex = 0; sectionIndex < sections.Length; sectionIndex++)
        {
            var reduced = ReduceOpen(sections[sectionIndex], tolerance);
            if (sectionIndex != 3 && reduced.Count > 0) reduced.RemoveAt(reduced.Count - 1);
            combined.AddRange(reduced);
        }
        return combined.Count <= 3 ? null : new Path<Point2<T>>(combined);
    }

    private static T Add<T>(T left, T right) where T : INumber<T>
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }

    private static T Subtract<T>(T left, T right) where T : INumber<T>
    {
#if DEBUG
        return checked(left - right);
#else
        return unchecked(left - right);
#endif
    }

    private static T Multiply<T>(T left, T right) where T : INumber<T>
    {
#if DEBUG
        return checked(left * right);
#else
        return unchecked(left * right);
#endif
    }

    private static List<Point2<T>> ReduceOpen<T>(IReadOnlyList<Point2<T>> original, double tolerance) where T : INumber<T>
    {
        if (original.Count <= 2 || tolerance == 0) return [.. original];
        var squaredTolerance = tolerance * tolerance;
        var radial = new List<Point2<T>> { original[0] };
        var previous = original[0];
        foreach (var point in original.Skip(1))
        {
            if (SquaredDistance(point, previous) > squaredTolerance * 0.5)
            {
                radial.Add(point);
                previous = point;
            }
        }
        if (previous != original[^1]) radial.Add(original[^1]);

        var simplified = new List<Point2<T>> { radial[0] };
        SimplifyDouglasPeucker(radial, 0, radial.Count - 1, squaredTolerance, simplified);
        simplified.Add(radial[^1]);
        return simplified;
    }

    private static double SquaredDistance<T>(Point2<T> left, Point2<T> right) where T : INumber<T>
    {
        var dx = Subtract(left.X, right.X);
        var dy = Subtract(left.Y, right.Y);
        return double.CreateChecked(Add(Multiply(dx, dx), Multiply(dy, dy)));
    }

    private static double SquaredSegmentDistance<T>(Point2<T> point, Point2<T> start, Point2<T> end) where T : INumber<T>
    {
        var x = double.CreateChecked(start.X);
        var y = double.CreateChecked(start.Y);
        var dx = double.CreateChecked(end.X) - x;
        var dy = double.CreateChecked(end.Y) - y;
        if (dx != 0 || dy != 0)
        {
            var t = ((double.CreateChecked(point.X) - x) * dx + (double.CreateChecked(point.Y) - y) * dy) / (dx * dx + dy * dy);
            if (t > 1) { x = double.CreateChecked(end.X); y = double.CreateChecked(end.Y); }
            else if (t > 0) { x += dx * t; y += dy * t; }
        }
        dx = double.CreateChecked(point.X) - x;
        dy = double.CreateChecked(point.Y) - y;
        return dx * dx + dy * dy;
    }

    private static void SimplifyDouglasPeucker<T>(IReadOnlyList<Point2<T>> points, int first, int last, double tolerance, List<Point2<T>> simplified) where T : INumber<T>
    {
        var maximum = tolerance;
        var index = 0;
        for (var current = first + 1; current < last; current++)
        {
            var distance = SquaredSegmentDistance(points[current], points[first], points[last]);
            if (distance > maximum) { index = current; maximum = distance; }
        }
        if (maximum > tolerance)
        {
            if (index - first > 1) SimplifyDouglasPeucker(points, first, index, tolerance, simplified);
            simplified.Add(points[index]);
            if (last - index > 1) SimplifyDouglasPeucker(points, index, last, tolerance, simplified);
        }
    }
}
