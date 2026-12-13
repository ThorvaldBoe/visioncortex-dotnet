using System.Globalization;
using System.Numerics;
using Xunit;

namespace VisionCortex.Tests;

public sealed class GenericPathParityTests
{
    [Fact]
    public void Generic_path_container_svg_and_reduction_match_pinned_rust_output()
    {
        var values = Path<int>.New();
        values.Add(3);
        values.Add(5);
        values.Add(8);
        var initialCount = values.Count;
        var wasEmpty = values.IsEmpty;
        var index = values[1];
        var slice = string.Join(',', values[1..].Select(Format));
        Assert.True(values.TryPop(out var popped));
        var collection = $"collection|{initialCount}|{wasEmpty.ToString().ToLowerInvariant()}|{index}|{slice}|{Format(popped)}";
        var afterPop = $"collection-after-pop|{values.Count}|{string.Join(',', values.Select(Format))}";

        var open = Path<Point2<int>>.FromPoints([new(0, 0), new(1, 0), new(1, 1)]);
        var closed = open.ToClosed();
        var offset = closed.ToOpen();
        offset.Offset(new Point2<int>(1, -1));
        var openClosed = $"open-close|{Points(open)}|{Points(closed)}|{Points(closed.ToOpen())}";
        var offsetLine = $"offset|{Points(offset)}";
        var svgOpen = $"svg-open|{open.ToSvgString(false, new Point2<int>(1, 2))}";
        var svgClosed = $"svg-closed|{closed.ToSvgString(true, default(Point2<int>))}";

        var reducible = Path<Point2<int>>.FromPoints([
            new(0, 0), new(1, 0), new(10, 0), new(10, 9), new(10, 10), new(0, 10), new(0, 9), new(0, 0),
        ]);
        var reduced = reducible.Reduce(.5);
        var reduceLine = $"reduce|{(reduced is null ? "none" : Points(reduced))}";
        var floatPath = Path<Point2<double>>.FromPoints([
            new(0, 0), new(1, 0), new(2, .1), new(3, 0), new(3, 3), new(0, 3), new(0, 0),
        ]);
        var reduceFloatLine = $"reduce-f64|{(floatPath.Reduce(.2) is { } result ? Points(result) : "none")}";
        var emptyReduceLine = $"reduce-empty|{Capture(() => Path<Point2<int>>.New().Reduce(1))}";
        var openReduceLine = $"reduce-open|{Capture(() => Path<Point2<int>>.FromPoints([new(0, 0), new(2, 0), new(0, 2)]).Reduce(1))}";

        var actual = string.Join('\n', collection, afterPop, openClosed, offsetLine, svgOpen, svgClosed, reduceLine, reduceFloatLine, emptyReduceLine, openReduceLine) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "generic-path.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    private static string Format<T>(T value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    private static string Points<T>(Path<Point2<T>> path) where T : INumber<T> => string.Join(';', path.Select(point => $"{Format(point.X)},{Format(point.Y)}"));

    private static string Capture<T>(Func<T> action)
    {
        try { _ = action(); return "returned"; }
        catch (InvalidOperationException) { return "panic"; }
        catch (OverflowException) { return "panic"; }
    }
}
