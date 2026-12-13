using Xunit;

namespace VisionCortex.Tests;

public sealed class PointF64EqualityParityTests
{
    [Fact]
    public void Point_equality_matches_rust_partial_eq_for_ieee_values()
    {
        var points = new[]
        {
            new PointF64(0,0), new PointF64(-0.0,0),
            new PointF64(double.PositiveInfinity,1), new PointF64(double.PositiveInfinity,1),
            new PointF64(double.NegativeInfinity,1),
            new PointF64(BitConverter.Int64BitsToDouble(0x7ff8000000000000),1),
            new PointF64(BitConverter.Int64BitsToDouble(0x7ff8000000000001),1),
            new PointF64(1,BitConverter.Int64BitsToDouble(0x7ff8000000000000)),
            new PointF64(1,BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000001))),
            new PointF64(1,2), new PointF64(1,2),
        };
        var lines = new List<string>();
        for (var i=0;i<points.Length;i++)
        for (var j=0;j<points.Length;j++)
            lines.Add($"{i}|{j}|{(points[i] == points[j] ? "true" : "false")}");
        var actual=string.Join('\n',lines)+"\n";
        var fixture=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","Points","f64-equality.snap")).Replace("\r\n","\n");
        Assert.Equal(fixture,actual);
    }
}
