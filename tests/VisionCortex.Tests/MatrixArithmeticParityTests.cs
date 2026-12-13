using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class MatrixArithmeticParityTests
{
    [Fact]
    public void Seeded_matrix_products_transpose_dot_and_scale_match_pinned_rust_bits()
    {
        static ulong Next(ref ulong state)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return state;
        }

        static double Value(ref ulong state)
        {
            var mantissa = (int)((Next(ref state) >> 32) % 20001) - 10000;
            var exponent = (int)(Next(ref state) % 31) - 15;
            return mantissa / 256.0 * Math.ScaleB(1.0, exponent);
        }

        static string Bits(IEnumerable<double> values) => string.Join(',', values.Select(value =>
            unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16", System.Globalization.CultureInfo.InvariantCulture)));

        var shapes = new (int Rows, int Inner, int Columns)[]
        {
            (1, 1, 1), (2, 2, 3), (3, 4, 2), (4, 3, 5), (5, 7, 1), (6, 2, 4),
            (7, 5, 3), (8, 1, 6), (9, 3, 2), (10, 10, 10), (2, 7, 9), (3, 8, 1),
            (4, 9, 6), (5, 1, 10), (7, 10, 4), (8, 6, 7), (9, 2, 5), (10, 4, 8),
        };
        var state = 0x4d41_5441_5249_5448UL;
        var lines = new List<string>(256);
        for (var caseIndex = 0; caseIndex < 256; caseIndex++)
        {
            var (rows, inner, columns) = shapes[caseIndex % shapes.Length];
            var left = new double[rows, inner];
            var right = new double[inner, columns];
            var vector = new double[inner];
            for (var row = 0; row < rows; row++)
            for (var column = 0; column < inner; column++) left[row, column] = Value(ref state);
            for (var row = 0; row < inner; row++)
            for (var column = 0; column < columns; column++) right[row, column] = Value(ref state);
            for (var index = 0; index < inner; index++) vector[index] = Value(ref state);
            var scalar = Value(ref state);

            var leftMatrix = new Matrix(left);
            var rightMatrix = new Matrix(right);
            var product = Matrix.Multiply(leftMatrix, rightMatrix);
            var vectorProduct = leftMatrix.Multiply(vector);
            var dot = Matrix.DotVV(left.Cast<double>().Take(inner).ToArray(), vector);
            var transpose = leftMatrix.Transpose();
            var scaled = new Matrix(left);
            scaled.Scale(scalar);
            const double epsilon = 0.0009765625;
            var comparison = (double[,])left.Clone();
            comparison[0, 0] += caseIndex % 2 == 0 ? epsilon : epsilon * 2.0;
            var equal = leftMatrix.Equals(new Matrix(comparison), epsilon);

            lines.Add($"case={caseIndex:000}|shape={rows}x{inner}x{columns}|left={Bits(left.Cast<double>())}|right={Bits(right.Cast<double>())}|vector={Bits(vector)}|scalar={unchecked((ulong)BitConverter.DoubleToInt64Bits(scalar)):x16}|mm={Bits(product.M.Cast<double>())}|mv={Bits(vectorProduct)}|dot={unchecked((ulong)BitConverter.DoubleToInt64Bits(dot)):x16}|transpose={Bits(transpose.M.Cast<double>())}|scale={Bits(scaled.M.Cast<double>())}|comparison={Bits(comparison.Cast<double>())}|epsilon={unchecked((ulong)BitConverter.DoubleToInt64Bits(epsilon)):x16}|eq={equal.ToString().ToLowerInvariant()}");
        }

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "arithmetic-random-debug.snap";
#else
        const string fixtureName = "arithmetic-random-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Matrix", fixtureName)).Replace("\r\n", "\n");
        if (fixture != actual)
        {
            var expectedLines = fixture.Split('\n');
            var actualLines = actual.Split('\n');
            var first = 0;
            while (first < Math.Min(expectedLines.Length, actualLines.Length) && expectedLines[first] == actualLines[first]) first++;
            Assert.Fail($"Matrix arithmetic output differs at line {first + 1}: Rust [{expectedLines.ElementAtOrDefault(first)}], .NET [{actualLines.ElementAtOrDefault(first)}]");
        }
    }
}
