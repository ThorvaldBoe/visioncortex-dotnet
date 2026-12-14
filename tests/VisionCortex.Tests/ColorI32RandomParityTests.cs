using Xunit;

namespace VisionCortex.Tests;

public sealed class ColorI32RandomParityTests
{
    [Fact]
    public void Seeded_color_integer_operations_match_all_pinned_profile_outputs()
    {
        static string Capture(Func<string> operation)
        {
            try { return operation(); }
            catch (Exception) { return "panic"; }
        }

        static string Show(ColorI32 color) => $"{color.R},{color.G},{color.B}";
        static int Value(ref ulong state, int testCase)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            var random = state;
            return (testCase % 4) switch
            {
                0 => unchecked((int)(uint)random),
                1 => (int)(random % 65536) - 32768,
                2 => new[] { int.MinValue, int.MinValue + 1, -1, 0, 1, int.MaxValue - 1, int.MaxValue }[(int)(random % 7)],
                _ => (int)(random % 320),
            };
        }

        var state = 0x51A7_15E5_D15C_A11EUL;
        var lines = new List<string>(1024);
        for (var testCase = 0; testCase < 1024; testCase++)
        {
            var a = new ColorI32(Value(ref state, testCase), Value(ref state, testCase + 1), Value(ref state, testCase + 2));
            var b = new ColorI32(Value(ref state, testCase + 3), Value(ref state, testCase + 4), Value(ref state, testCase + 5));
            lines.Add($"case={testCase:000}|a={Show(a)}|b={Show(b)}" +
                $"|add={Capture(() => Show(a.Add(b)))}" +
                $"|diff={Capture(() => Show(a.Diff(b)))}" +
                $"|distance-squared={Capture(() => a.DistanceSquared(b).ToString(System.Globalization.CultureInfo.InvariantCulture))}" +
                $"|grayscale={Capture(() => a.Grayscale.ToString(System.Globalization.CultureInfo.InvariantCulture))}" +
                $"|absolute={Capture(() => a.Absolute.ToString(System.Globalization.CultureInfo.InvariantCulture))}" +
                $"|to-color={Capture(() => { var color = a.ToColor(); return $"{color.R},{color.G},{color.B}"; })}");
        }

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "random-debug.snap";
#else
        const string fixtureName = "random-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Color", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
