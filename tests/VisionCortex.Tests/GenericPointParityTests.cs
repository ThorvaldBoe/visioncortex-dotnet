using System.Globalization;
using Xunit;

namespace VisionCortex.Tests;

public sealed class GenericPointParityTests
{
    [Fact]
    public void Generic_point_and_polar_operations_match_pinned_rust_output()
    {
        var integer = new Point2<long>(3, 4);
        var other = new Point2<long>(-1, 7);
        var origin = default(Point2<long>);
        var clockwise = integer.Rotate90Deg(origin, clockwise: true);
        var counterclockwise = integer.Rotate90Deg(origin, clockwise: false);
        var scaled = integer * 3;
        var divided = integer / 2;
        var integerLine = $"integer|dot={integer.Dot(other)}|length_squared={integer.LengthSquared}|translate={Format(integer.Translate(other))}|subtract={Format(integer - other)}|rotate_cw={Format(clockwise)}|rotate_ccw={Format(counterclockwise)}|scaled={Format(scaled)}|divided={Format(divided)}|zero={origin.IsZero.ToString().ToLowerInvariant()}";

        var point = new Point2<double>(3, 4);
        var floatOrigin = default(Point2<double>);
        var polar = point.ToPolar();
        var normalized = point.Normalized();
        var zeroNormalized = floatOrigin.GetNormalized();
        var rotated = point.Rotate(floatOrigin, 0);
        var rotateAboutOrigin = point.RotateAboutOrigin(0);
        var polarPoint = new Polar2<double>(0, 2).ToPoint();
        var floatLine = $"float|dot={point.Dot(point)}|length_squared={point.LengthSquared}|norm={F12(point.Norm())}|distance={F12(point.DistanceTo(floatOrigin))}|normalized={F12(normalized.X)},{F12(normalized.Y)}|zero_normalized={FormatFloat(zeroNormalized.X)},{FormatFloat(zeroNormalized.Y)}|polar={F12(polar.A)},{F12(polar.R)}|rotate_zero={F12(rotated.X)},{F12(rotated.Y)}|rotate_origin_zero={F12(rotateAboutOrigin.X)},{F12(rotateAboutOrigin.Y)}|polar_zero={FormatFloat(polarPoint.X)},{FormatFloat(polarPoint.Y)}";
        var svgLine = $"svg|integer={new Point2<int>(-3, 4).ToSvgString()}|float={new Point2<double>(1.21786434, 2.98252586).ToSvgString(2)}";
        var point32 = new Point2<float>(3, 4);
        var polar32 = point32.ToPolar();
        var normalized32 = point32.GetNormalized();
        var rotated32 = point32.Rotate(default, .5f);
        var polarPoint32 = new Polar2<float>(0, 2).ToPoint();
        var float32Line = $"float32|dot={point32.Dot(point32)}|length_squared={point32.LengthSquared}|norm={F9(point32.Norm())}|distance={F9(point32.DistanceTo(default))}|normalized={F9(normalized32.X)},{F9(normalized32.Y)}|polar={F9(polar32.A)},{F9(polar32.R)}|rotate={F9(rotated32.X)},{F9(rotated32.Y)}|polar_zero={FormatFloat(polarPoint32.X)},{FormatFloat(polarPoint32.Y)}";

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Points", "generic-point.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, string.Join('\n', integerLine, floatLine, svgLine, float32Line) + "\n");
    }

    [Fact]
    public void Generic_integer_point_overflow_matches_pinned_rust_debug_and_release_profiles()
    {
        static string Capture(Func<string> operation)
        {
            try { return operation(); }
            catch (OverflowException) { return "panic"; }
        }
        static string Point(Point2<int> point) => $"{point.X},{point.Y}";

        var lines = new[]
        {
            $"add={Capture(() => Point(new Point2<int>(int.MaxValue, 0) + new Point2<int>(1, 0)))}",
            $"dot-product={Capture(() => new Point2<int>(50_000, 1).Dot(new(50_000, 1)).ToString(CultureInfo.InvariantCulture))}",
            $"dot-sum={Capture(() => new Point2<int>(32_768, 32_768).Dot(new(32_768, 32_768)).ToString(CultureInfo.InvariantCulture))}",
            $"rotate-negate={Capture(() => Point(new Point2<int>(0, int.MinValue).Rotate90Deg(default, clockwise: true)))}",
            $"divide-min-by-negative-one={Capture(() => Point(new Point2<int>(int.MinValue, 0) / -1))}",
        };
#if DEBUG
        const string fixtureName = "generic-point-overflow-debug.snap";
#else
        const string fixtureName = "generic-point-overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Points", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, string.Join('\n', lines) + "\n");
    }

    private static string Format<T>(Point2<T> point) where T : System.Numerics.INumber<T> => $"{point.X},{point.Y}";
    private static string F12(double value) => value.ToString("F12", CultureInfo.InvariantCulture);
    private static string F9(float value) => value.ToString("F9", CultureInfo.InvariantCulture);
    private static string FormatFloat(double value) => value.ToString("G", CultureInfo.InvariantCulture);
    private static string FormatFloat(float value) => value.ToString("G", CultureInfo.InvariantCulture);
}
