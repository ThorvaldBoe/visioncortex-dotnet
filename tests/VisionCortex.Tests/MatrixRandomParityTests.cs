using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class MatrixRandomParityTests
{
    [Fact]
    public void Seeded_finite_matrix_inverse_outputs_and_singular_outcomes_match_pinned_rust()
    {
        static ulong Next(ref ulong state)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return state;
        }

        static string Bits(IEnumerable<double> values) => string.Join(',', values.Select(value =>
            unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16", System.Globalization.CultureInfo.InvariantCulture)));

        var state = 0x4d41_5452_4958_5631UL;
        var lines = new List<string>(256);
        for (var caseIndex = 0; caseIndex < 256; caseIndex++)
        {
            var dimension = caseIndex % 12 + 1;
            var values = new double[dimension, dimension];
            for (var row = 0; row < dimension; row++)
            for (var column = 0; column < dimension; column++)
            {
                var sample = (int)((Next(ref state) >> 32) % 63) - 31;
                values[row, column] = sample / 256.0;
                if (row == column) values[row, column] += dimension + 1.0;
            }

            var shift = (int)(Next(ref state) % (ulong)dimension);
            var original = (double[,])values.Clone();
            for (var row = 0; row < dimension; row++)
            for (var column = 0; column < dimension; column++)
                values[row, column] = original[(row + shift) % dimension, column];

            if (caseIndex % 16 == 0)
            {
                if (dimension == 1) values[0, 0] = 0.0;
                else for (var column = 0; column < dimension; column++) values[dimension - 1, column] = values[dimension - 2, column];
            }
            else if (caseIndex % 16 == 1 && dimension > 1)
            {
                for (var column = 0; column < dimension; column++) values[dimension - 1, column] = values[dimension - 2, column];
                values[dimension - 1, dimension - 1] += Math.ScaleB(1.0, -40);
            }

            var matrix = new Matrix(values);
            Assert.Equal(((nuint)dimension,(nuint)dimension),matrix.DimensionsUSize);
            var inverse = matrix.Inverse();
            var inverseBits = inverse is null ? "none" : Bits(inverse.M.Cast<double>());
            lines.Add($"case={caseIndex:000}|n={dimension}|input={Bits(values.Cast<double>())}|inverse={inverseBits}");
        }

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "random-full-output-debug.snap";
#else
        const string fixtureName = "random-full-output-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Matrix", fixtureName)).Replace("\r\n", "\n");
        if (fixture != actual)
        {
            var expectedLines = fixture.Split('\n');
            var actualLines = actual.Split('\n');
            var first = 0;
            while (first < Math.Min(expectedLines.Length, actualLines.Length) && expectedLines[first] == actualLines[first]) first++;
            Assert.Fail($"Random matrix output differs at line {first + 1}: Rust [{expectedLines.ElementAtOrDefault(first)}], .NET [{actualLines.ElementAtOrDefault(first)}]");
        }
    }
}
