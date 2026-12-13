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

    [Fact]
    public void Floating_point_polar_and_color_values_use_ieee_partial_equality()
    {
        var doubleNan = double.NaN; var floatNan = float.NaN;
        var d0 = new Point2<double>(-0.0,0); var d1 = new Point2<double>(0,-0.0);
        var f0 = new Point2<float>(-0.0f,0); var f1 = new Point2<float>(0,-0.0f);
        var polar64 = new PolarF64(doubleNan,1); var polar32 = new PolarF32(floatNan,1);
        var polar64Copy = polar64; var polar32Copy = polar32;
        var color = new ColorF64(1,doubleNan,3); var hsv = new ColorHsv(1,doubleNan,3);
        var colorCopy = color; var hsvCopy = hsv;
        var lines = new[]
        {
            $"point2-f64|nan-self={(new Point2<double>(doubleNan,1)==new Point2<double>(doubleNan,1)).ToString().ToLowerInvariant()}|signed-zero-equal={(d0==d1).ToString().ToLowerInvariant()}",
            $"point2-f32|nan-self={(new Point2<float>(floatNan,1)==new Point2<float>(floatNan,1)).ToString().ToLowerInvariant()}|signed-zero-equal={(f0==f1).ToString().ToLowerInvariant()}",
            $"polar-f64|nan-self={(polar64==polar64Copy).ToString().ToLowerInvariant()}|ordinary-equal={(new PolarF64(1,2)==new PolarF64(1,2)).ToString().ToLowerInvariant()}",
            $"polar-f32|nan-self={(polar32==polar32Copy).ToString().ToLowerInvariant()}|ordinary-equal={(new PolarF32(1,2)==new PolarF32(1,2)).ToString().ToLowerInvariant()}",
            $"color-f64|nan-self={(color==colorCopy).ToString().ToLowerInvariant()}|ordinary-equal={(new ColorF64(1,2,3)==new ColorF64(1,2,3)).ToString().ToLowerInvariant()}",
            $"color-hsv|nan-self={(hsv==hsvCopy).ToString().ToLowerInvariant()}|ordinary-equal={(new ColorHsv(1,2,3)==new ColorHsv(1,2,3)).ToString().ToLowerInvariant()}",
        };
        var actual=string.Join('\n',lines)+"\n";
        var fixture=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","Points","floating-equality.snap")).Replace("\r\n","\n");
        Assert.Equal(fixture,actual);
    }
}
