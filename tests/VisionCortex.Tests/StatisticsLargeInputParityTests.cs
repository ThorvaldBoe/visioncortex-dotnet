using Xunit;

namespace VisionCortex.Tests;

public sealed class StatisticsLargeInputParityTests
{
    [Fact]
    public void Large_sample_histogram_and_percentiles_match_the_pinned_rust_outputs()
    {
        static string Capture(Func<string> operation)
        {
            try { return operation(); }
            catch (Exception) { return "panic"; }
        }

        var state = 0xA11C_E5E5_1234_5678UL;
        var builder = new SampleStatBuilder();
        for (var index = 0; index < 16_384; index++)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            builder.Add((int)((state >> 32) % 1024) - 512);
        }

        var output = new List<string>();
        uint[] percentiles = [0, 1, 25, 50, 90, 99, 100];
        foreach (var percentile in percentiles)
            output.Add($"before-{percentile}={Capture(() => builder.Percentile(percentile).ToString(System.Globalization.CultureInfo.InvariantCulture))}");

        var sample = builder.Build();
        output.Add($"sample={sample.Count},{sample.Mode},{sample.Median},{sample.MedianFrequency},{sample.HistogramBins},{BitConverter.DoubleToUInt64Bits(sample.Mean):x16},{BitConverter.DoubleToUInt64Bits(sample.Deviation):x16}");
        foreach (var percentile in percentiles)
            output.Add($"after-{percentile}={Capture(() => builder.Percentile(percentile).ToString(System.Globalization.CultureInfo.InvariantCulture))}");

        var actual = string.Join('\n', output) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Statistics", "large-input.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
