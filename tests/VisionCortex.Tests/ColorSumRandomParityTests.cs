using Xunit;

namespace VisionCortex.Tests;

public sealed class ColorSumRandomParityTests
{
    [Fact]
    public void Seeded_color_sum_operations_match_all_pinned_profile_outputs()
    {
        static string Capture(Func<string> action)
        {
            try { return action(); }
            catch (Exception) { return "panic"; }
        }
        static string Show(ColorSum sum) => $"{sum.R},{sum.G},{sum.B},{sum.A},{sum.Counter}";
        static ulong Next(ref ulong state)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return state;
        }
        static uint Value(ref ulong state, int index)
        {
            var random = Next(ref state);
            return (index % 5) switch
            {
                0 => (uint)random,
                1 => uint.MaxValue - (uint)(random % 4096),
                2 => new[] { 0u, 1u, 2u, uint.MaxValue - 1, uint.MaxValue }[(int)(random % 5)],
                3 => (uint)(random % 65536),
                _ => (uint)(random % 512),
            };
        }
        static byte Byte(ref ulong state) => (byte)Next(ref state);

        var state = 0xC010_5A11_5EED_2026UL;
        var lines = new List<string>(1024);
        for (var index = 0; index < 1024; index++)
        {
            var sum = new ColorSum
            {
                R = Value(ref state,index), G = Value(ref state,index+1), B = Value(ref state,index+2),
                A = Value(ref state,index+3), Counter = Value(ref state,index+4),
            };
            var color = new Color(Byte(ref state),Byte(ref state),Byte(ref state),Byte(ref state));
            var other = new ColorSum
            {
                R = Value(ref state,index+5), G = Value(ref state,index+6), B = Value(ref state,index+7),
                A = Value(ref state,index+8), Counter = Value(ref state,index+9),
            };
            lines.Add($"case={index:000}|sum={Show(sum)}|color={color.R},{color.G},{color.B},{color.A}|other={Show(other)}" +
                $"|add={Capture(() => { var value=sum; value.Add(color); return Show(value); })}" +
                $"|sub={Capture(() => { var value=sum; value.Subtract(color); return Show(value); })}" +
                $"|merge={Capture(() => { var value=sum; value.Merge(other); return Show(value); })}" +
                $"|unmerge={Capture(() => { var value=sum; value.Unmerge(other); return Show(value); })}" +
                $"|average={Capture(() => { var value=sum.Average(); return $"{value.R},{value.G},{value.B},{value.A}"; })}");
        }
        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "sum-random-debug.snap";
#else
        const string fixtureName = "sum-random-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","Color",fixtureName)).Replace("\r\n","\n");
        Assert.Equal(fixture,actual);
    }
}

