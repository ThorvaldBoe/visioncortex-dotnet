using Xunit;

namespace VisionCortex.Tests;

public sealed class StatisticsOverflowTests
{
    [Fact]
    public void Statistics_i32_overflow_matches_pinned_debug_and_release_profiles()
    {
        var lines = new[]
        {
            $"simple-sum={Capture(SimpleSum)}",
            $"simple-square={Capture(SimpleSquare)}",
            $"median={Capture(() => SampleStatBuilder.Median([int.MaxValue, int.MaxValue]).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
            $"median-frequency={Capture(() => SampleStatBuilder.MedianFrequency([1, 2], new Dictionary<int, int> { [1] = int.MaxValue, [2] = 1 }).ToString(System.Globalization.CultureInfo.InvariantCulture))}",
        };
#if DEBUG
        const string fixtureName = "overflow-debug.snap";
#else
        const string fixtureName = "overflow-release.snap";
#endif
        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Statistics", fixtureName));
        Assert.Equal(expected, string.Join('\n', lines) + "\n");

        static string SimpleSum()
        {
            var builder = new SimpleStatBuilder();
            for (var i = 0; i < 46_342; i++) builder.Add(46_340);
            return Format(builder.Build());
        }

        static string SimpleSquare()
        {
            var builder = new SimpleStatBuilder();
            builder.Add(46_341);
            return Format(builder.Build());
        }

        static string Format(SimpleStat stat) => $"{stat.Count},{BitConverter.DoubleToUInt64Bits(stat.Mean):x16},{BitConverter.DoubleToUInt64Bits(stat.Deviation):x16}";

        static string Capture(Func<string> operation)
        {
            try { return operation(); }
            catch (OverflowException) { return "panic"; }
        }
    }
}
