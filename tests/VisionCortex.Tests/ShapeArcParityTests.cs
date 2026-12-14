using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ShapeArcParityTests
{
    [Fact]
    public void Circular_arcs_and_approximate_circles_match_all_pinned_float_bits_and_failures()
    {
        static string Points(Spline spline) => string.Join(';', spline.Points.Select(static point => $"{BitConverter.DoubleToInt64Bits(point.X):x16},{BitConverter.DoubleToInt64Bits(point.Y):x16}"));
        static string Capture(Func<string> action)
        {
            try { return action(); }
            catch (Exception exception) when (exception is OverflowException or ArgumentException) { return "panic"; }
        }

        var lines = new List<string> { $"profile={(IsDebug() ? "debug" : "release")}" };
        var arcs = new (string Name, PointI32 Start, PointI32 Corner, PointI32 End)[]
        {
            ("east-north", new(0, 0), new(10, 0), new(10, 10)),
            ("east-south", new(0, 0), new(10, 0), new(10, -10)),
            ("west-north", new(10, 0), new(0, 0), new(0, 10)),
            ("west-south", new(10, 0), new(0, 0), new(0, -10)),
            ("north-east", new(0, 0), new(0, 10), new(10, 10)),
            ("north-west", new(0, 0), new(0, 10), new(-10, 10)),
            ("south-east", new(0, 10), new(0, 0), new(10, 0)),
            ("south-west", new(0, 10), new(0, 0), new(-10, 0)),
            ("translated", new(-31, 27), new(-7, 27), new(-7, 3)),
            ("zero-radius", new(0, 0), new(10, 0), new(0, 10)),
            ("non-quarter", new(0, 0), new(10, 0), new(15, 2)),
            ("unsupported-diagonal", new(0, 0), new(10, 10), new(20, 20)),
        };
        foreach (var (name, start, corner, end) in arcs)
            lines.Add($"arc|{name}|{Capture(() => Points(ShapeArcs.CircularArc(start, corner, end)))}");

        foreach (var (name, leftTop, diameter) in new (string, PointI32, int)[]
        {
            ("zero", new(0, 0), 0),
            ("one", new(0, 0), 1),
            ("odd", new(0, 0), 7),
            ("even", new(10, 20), 20),
            ("negative-offset", new(-17, -23), 11),
            ("negative-one", new(0, 0), -1),
            ("negative-even", new(5, -7), -8),
            ("max-coordinate", new(int.MaxValue, 0), 2),
            ("y-coordinate-overflow", new(0, int.MaxValue), 2),
            ("negative-overflow", new(int.MinValue, 0), -2),
        })
            lines.Add($"circle|{name}|{Capture(() => Points(ShapeArcs.ApproximateCircle(leftTop, diameter)))}");

        var allProfiles = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Shape", "arcs-full-output.snap")).Replace("\r\n", "\n");
        var profileMarker = $"profile={(IsDebug() ? "debug" : "release")}\n";
        var profileStart = allProfiles.IndexOf(profileMarker, StringComparison.Ordinal);
        Assert.True(profileStart >= 0, $"Fixture is missing {profileMarker.Trim()}.");
        var profileEnd = allProfiles.IndexOf("\nprofile=", profileStart + profileMarker.Length, StringComparison.Ordinal);
        var fixture = profileEnd < 0 ? allProfiles[profileStart..] : allProfiles[profileStart..(profileEnd + 1)];
        Assert.Equal(fixture, string.Join('\n', lines) + "\n");
    }

    private static bool IsDebug()
    {
#if DEBUG
        return true;
#else
        return false;
#endif
    }
}
