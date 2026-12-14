using System.Globalization;
using VisionCortex;

namespace VisionCortex.PolyPartition;

public enum Orientation { Clockwise = -1, None = 0, CounterClockwise = 1 }
public enum VertexType { Null = -1, Regular = 0, Start = 1, End = 2, Split = 3, Merge = 4 }

/// <summary>Shared point list and hole flag for polygon objects.</summary>
public sealed class PolygonProps
{
    public List<PointF64> Points { get; set; } = [];
    public bool IsHole { get; set; }
    public PolygonProps() { }
    public PolygonProps(IEnumerable<PointF64> points, bool isHole = false)
    {
        Points = [.. points]; IsHole = isHole;
    }
    public nuint NumPoints => (nuint)Points.Count;
    public int PointCount => Points.Count;
    public PointF64? GetPointSafe(int index) => (uint)index < (uint)Points.Count ? Points[index] : null;
    public PointF64? GetPointSafe(nuint index) => index < (nuint)Points.Count ? Points[(int)index] : null;
    public void Clear() => Points.Clear();
    public void Invert() => Points.Reverse();
    public Orientation GetOrientation()
    {
        double area = 0;
        for (var current = 0; current < Points.Count; current++)
        {
            var next = (current + 1) % Points.Count;
            var a = Points[current]; var b = Points[next];
            area += a.X * b.Y - a.Y * b.X;
        }
        return area > 0 ? Orientation.CounterClockwise : area < 0 ? Orientation.Clockwise : Orientation.None;
    }
    public void SetOrientation(Orientation orientation)
    {
        var current = GetOrientation();
        if (current != Orientation.None && current != orientation) Invert();
    }
    public bool IsValid => PointCount >= 3;
    public string Dump(bool decimalCoordinates)
    {
        var lines = new List<string> { NumPoints.ToString(CultureInfo.InvariantCulture), IsHole ? "1" : "0" };
        foreach (var point in Points)
        {
            var x = decimalCoordinates ? Format(point.X) : ((int)point.X).ToString(CultureInfo.InvariantCulture);
            var y = decimalCoordinates ? Format(point.Y) : ((int)point.Y).ToString(CultureInfo.InvariantCulture);
            lines.Add($"{x} {y}");
        }
        return string.Join("\n", lines);
    }
    public override string ToString()
    {
        var items = new List<string> { IsHole ? "HOLE" : "SOLID" };
        items.AddRange(Points.Select(p => $"({Format(p.X)}, {Format(p.Y)})"));
        return "<" + string.Join(", ", items) + ">\n";
    }
    private static string Format(double value) => value.ToString("G", CultureInfo.InvariantCulture);
}

public interface IPolygon
{
    PolygonProps Props { get; }
    nuint NumPoints => Props.NumPoints;
    int PointCount => Props.PointCount;
    PointF64 GetPoint(int index) => Props.Points[index];
    PointF64 GetPoint(nuint index) => Props.Points[checked((int)index)];
    void SetPoint(int index, PointF64 point) => Props.Points[index] = point;
    void SetPoint(nuint index, PointF64 point) => Props.Points[checked((int)index)] = point;
    bool IsHole => Props.IsHole;
}

/// <summary>Generic polygon model used by all polygon partition algorithms.</summary>
public sealed class Polygon : IPolygon
{
    public PolygonProps Props { get; }
    public Polygon() : this(new PolygonProps()) { }
    public Polygon(PolygonProps props) => Props = props ?? throw new ArgumentNullException(nameof(props));
    public static Polygon FromPointsAndIsHole(IEnumerable<PointF64> points, bool isHole) => new(new(points, isHole));
    public static Polygon Triangle(PointF64 p1, PointF64 p2, PointF64 p3) => new(new([p1, p2, p3]));
    public bool IsValid => Props.IsValid;
    public nuint NumPoints => Props.NumPoints;
    public int PointCount => Props.PointCount;
    public PointF64 GetPoint(int index) => Props.Points[index];
    public PointF64 GetPoint(nuint index) => Props.Points[checked((int)index)];
    public void SetPoint(int index, PointF64 point) => Props.Points[index] = point;
    public void SetPoint(nuint index, PointF64 point) => Props.Points[checked((int)index)] = point;
    public bool IsHole => Props.IsHole;
    public Polygon Clone() => FromPointsAndIsHole(Props.Points, Props.IsHole);
}

public sealed record PartitionVertexInfo(bool IsActive, bool IsConvex, bool IsEar, PointF64 Point, double Angle);

public sealed class PartitionVertex
{
    private nuint _previous;
    private nuint _next;
    public PartitionVertexInfo Info { get; set; } = new(false, false, false, default, 0);
    public int Previous { get => checked((int)_previous); set => _previous = (nuint)value; }
    public int Next { get => checked((int)_next); set => _next = (nuint)value; }
    public nuint PreviousUSize { get => _previous; set => _previous = value; }
    public nuint NextUSize { get => _next; set => _next = value; }
    public PartitionVertexInfo GetInfo() => Info with { };
    public void SetInfo(PartitionVertexInfo info) => Info = info ?? throw new ArgumentNullException(nameof(info));
}
