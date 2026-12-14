using Xunit;

namespace VisionCortex.Tests;

public sealed class TransformTests
{
    [Fact]
    public void Rectangular_transform_matches_scale_and_offset_examples()
    {
        var a = BoundingRect.NewXYWH(1,1,2,2);
        Assert.Equal(new PointI32(3,3), RectangularTransform.NewRectRect(a,BoundingRect.NewXYWH(2,2,2,2)).Transform(new(2,2)));
        Assert.Equal(new PointI32(4,4), RectangularTransform.NewRectRect(a,BoundingRect.NewXYWH(2,2,4,4)).Transform(new(2,2)));
        Assert.Equal(new BoundingRect(2,2,6,6), RectangularTransform.NewRectRect(a,BoundingRect.NewXYWH(2,2,4,4)).TransformRect(a));
    }

    [Fact]
    public void Rectangular_transform_keeps_rust_integer_truncation_and_empty_passthrough()
    {
        var transform=RectangularTransform.NewRectRect(
            BoundingRect.NewXYWH(0,0,3,3),BoundingRect.NewXYWH(10,20,1,1));
        Assert.Equal(new PointI32(10,20),transform.Transform(new(-1,-1)));
        Assert.Equal(new PointI32(10,20),transform.Transform(new(2,2)));

        var empty=RectangularTransform.NewRectRect(default,BoundingRect.NewXYWH(10,20,5,5));
        Assert.Equal(new PointI32(-7,12),empty.Transform(new(-7,12)));
    }

    [Fact]
    public void Rectangular_transform_overflow_matches_pinned_debug_and_release_arithmetic()
    {
        var cases = new[]
        {
            (new RectangularTransform(new(0, 0, 2, 1), new(0, 0, 2, 1)), new PointI32(int.MaxValue, 0)),
            (new RectangularTransform(new(0, 0, 1, 1), new(int.MaxValue - 1, 0, int.MaxValue, 1)), new PointI32(2, 0)),
            (new RectangularTransform(new(0, 0, -1, 1), new(0, 0, 1, 1)), new PointI32(int.MinValue, 0)),
        };
        var outcomes = cases.Select(item => Capture(() => item.Item1.Transform(item.Item2))).ToArray();
#if DEBUG
        Assert.Equal(new[] { "panic", "panic", "panic" }, outcomes);
#else
        Assert.Equal(new[] { "ok:-1,0", "ok:-2147483648,0", "panic" }, outcomes);
#endif

        static string Capture(Func<PointI32> transform)
        {
            try { var point = transform(); return $"ok:{point.X},{point.Y}"; }
            catch (Exception) { return "panic"; }
        }
    }

    [Fact]
    public void Seeded_rectangular_transforms_match_all_coordinates_and_profile_failures()
    {
        static ulong Next(ref ulong state)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return state;
        }
        static int Coord(ref ulong state) => unchecked((int)Next(ref state));
        static string CapturePoint(RectangularTransform transform, PointI32 point)
        {
            try { var output = transform.Transform(point); return $"ok:{output.X},{output.Y}"; }
            catch (Exception) { return "panic"; }
        }
        static string CaptureRect(RectangularTransform transform, BoundingRect rect)
        {
            try { var output = transform.TransformRect(rect); return $"ok:{output.Left},{output.Top},{output.Right},{output.Bottom}"; }
            catch (Exception) { return "panic"; }
        }

        var state = 0x5452_414e_5346_5631UL;
        var lines = new List<string>(256);
        for (var caseIndex = 0; caseIndex < 256; caseIndex++)
        {
            var aLeft = (int)(Next(ref state) % 2_000_001) - 1_000_000;
            var aTop = (int)(Next(ref state) % 2_000_001) - 1_000_000;
            var aWidth = 1 + (int)(Next(ref state) % 65535);
            var aHeight = 1 + (int)(Next(ref state) % 65535);
            var bWidth = 1 + (int)(Next(ref state) % 65535);
            var bHeight = 1 + (int)(Next(ref state) % 65535);
            var bLeft = Math.Clamp(Coord(ref state), int.MinValue, int.MaxValue - bWidth);
            var bTop = Math.Clamp(Coord(ref state), int.MinValue, int.MaxValue - bHeight);
            var a = new BoundingRect(aLeft, aTop, aLeft + aWidth, aTop + aHeight);
            var b = new BoundingRect(bLeft, bTop, bLeft + bWidth, bTop + bHeight);
            var transform = RectangularTransform.NewRectRect(a, b);
            var point = new PointI32(Coord(ref state), Coord(ref state));
            var rect = new BoundingRect(Coord(ref state), Coord(ref state), Coord(ref state), Coord(ref state));
            lines.Add($"random-transform={caseIndex:000}|a={a.Left},{a.Top},{a.Right},{a.Bottom}|b={b.Left},{b.Top},{b.Right},{b.Bottom}|p={point.X},{point.Y}|point={CapturePoint(transform, point)}|r={rect.Left},{rect.Top},{rect.Right},{rect.Bottom}|rect={CaptureRect(transform, rect)}");
        }

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "rectangular-random-debug.snap";
#else
        const string fixtureName = "rectangular-random-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Transforms", fixtureName)).Replace("\r\n", "\n");
        if (fixture != actual)
        {
            var expectedLines = fixture.Split('\n');
            var actualLines = actual.Split('\n');
            var first = 0;
            while (first < Math.Min(expectedLines.Length, actualLines.Length) && expectedLines[first] == actualLines[first]) first++;
            Assert.Fail($"Rectangular transform differs at line {first + 1}: Rust [{expectedLines.ElementAtOrDefault(first)}], .NET [{actualLines.ElementAtOrDefault(first)}]");
        }
    }

    [Fact]
    public void Matrix_transpose_multiply_inverse_and_singular_behavior()
    {
        var matrix = new Matrix(new double[,] { { 1,0,0 }, { 3,5,0 }, { 2,1,8 } });
        var expected = new Matrix(new double[,] { {1,0,0}, {-0.6,0.2,0}, {-0.175,-0.025,0.125} });
        Assert.True(matrix.Inverse()!.Equals(expected,1e-7));
        Assert.Equal(3, matrix.Transpose().Rows);
        Assert.Equal(11, Matrix.Multiply(new Matrix(new double[,]{{1,2},{3,4}}),new Matrix(new double[,]{{1},{2}})).M[1,0]);
        Assert.Equal(new[] { 1.0, 13.0, 28.0 }, matrix.Multiply(new[] { 1.0, 2.0, 3.0 }));
        Assert.Equal("Matrix([\n    [1.0, 0.0, 0.0],\n    [0.0, 1.0, 0.0],\n    [0.0, 0.0, 1.0],\n])", Matrix.Identity(3).ToString());
        Assert.Null(new Matrix(new double[,]{{1,2},{2,4}}).Inverse());

        var zero = new Matrix(2, 3);
        Assert.Equal(2, zero.Rows); Assert.Equal(3, zero.Columns);
        Assert.Equal(0, zero.M[1, 2]);
        Assert.Equal(70, Matrix.DotVV(new[] { 1.0, 2.0, 3.0, 4.0 }, new[] { 5.0, 6.0, 7.0, 8.0 }));
        Assert.Equal(20, Matrix.DotVV(new[] { 1.0, 2.0, 3.0 }, new[] { 2.0, 3.0, 4.0 }));
        Assert.Equal(21, Matrix.DotVV(new[] { 3.0 }, new[] { 7.0 }));
        Assert.Throws<ArgumentException>(() => Matrix.DotVV(new[] { 1.0 }, new[] { 1.0, 2.0 }));
    }

    [Fact]
    public void Matrix_zero_inner_dimension_failures_match_pinned_rust()
    {
        var matrix = new Matrix(2, 0);
        Assert.Throws<IndexOutOfRangeException>(() => matrix.Multiply(Array.Empty<double>()));
        Assert.Throws<IndexOutOfRangeException>(() => Matrix.Multiply(matrix, new Matrix(0, 2)));
        Assert.Throws<ArgumentException>(() => Matrix.DotVV(Array.Empty<double>(), Array.Empty<double>()));
    }

    [Fact]
    public void Matrix_zero_output_dimensions_match_pinned_const_generic_behavior()
    {
        var noRows = new Matrix(0, 3);
        Assert.Empty(noRows.Multiply(new[] { 1.0, 2.0, 3.0 }));
        var noRowsProduct = Matrix.Multiply(noRows, new Matrix(3, 2));
        Assert.Equal(0, noRowsProduct.Rows);
        Assert.Equal(2, noRowsProduct.Columns);

        var noColumns = Matrix.Multiply(new Matrix(2, 3), new Matrix(3, 0));
        Assert.Equal(2, noColumns.Rows);
        Assert.Equal(0, noColumns.Columns);

        Assert.Throws<IndexOutOfRangeException>(() => Matrix.Multiply(new Matrix(2, 0), new Matrix(0, 2)));
    }

    [Fact]
    public void Matrix_inverse_matches_pinned_pivot_and_degenerate_cases()
    {
        var pivot = new Matrix(new double[,] { { 0, 2 }, { 1, 3 } }).Inverse()!;
        Assert.Equal(new[,] { { -1.5, 1.0 }, { 0.5, 0.0 } }, pivot.M);
        Assert.Null(new Matrix(new double[,] { { 0, 1 }, { 0, 2 } }).Inverse());
        Assert.Equal(-0.25, new Matrix(new double[,] { { -4 } }).Inverse()!.M[0, 0]);

        var empty = new Matrix(0, 0).Inverse()!;
        Assert.Equal(0, empty.Rows);
        Assert.Equal(0, empty.Columns);
    }

    [Fact]
    public void Matrix_inverse_matches_exact_pivot_tie_and_nonfinite_bits()
    {
        var tied = new Matrix(new double[,] { { 1, 2 }, { 1, -1 } }).Inverse()!;
        Assert.Equal(new long[]
        {
            0x3fd5555555555556, 0x3fe5555555555555,
            0x3fd5555555555555, unchecked((long)0xbfd5555555555555),
        }, new[]
        {
            BitConverter.DoubleToInt64Bits(tied.M[0,0]), BitConverter.DoubleToInt64Bits(tied.M[0,1]),
            BitConverter.DoubleToInt64Bits(tied.M[1,0]), BitConverter.DoubleToInt64Bits(tied.M[1,1]),
        });
        var rustCanonicalNaN = BitConverter.Int64BitsToDouble(0x7ff8000000000000);
        var payloadNaN = BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000001));
        Assert.Equal(0x7ff8000000000000L, BitConverter.DoubleToInt64Bits(new Matrix(new[,] { { rustCanonicalNaN } }).Inverse()!.M[0,0]));
        Assert.Equal(unchecked((long)0xfff8000000000001), BitConverter.DoubleToInt64Bits(new Matrix(new[,] { { payloadNaN } }).Inverse()!.M[0,0]));
        Assert.Equal(0L, BitConverter.DoubleToInt64Bits(new Matrix(new[,] { { double.PositiveInfinity } }).Inverse()!.M[0,0]));
    }

    [Fact]
    public void Matrix_inverse_nonfinite_pivot_interactions_match_pinned_bits()
    {
        static string Bits(Matrix? matrix)
        {
            if (matrix is null) return "none";
            var values = new List<string>();
            for (var row = 0; row < matrix.Rows; row++)
            for (var column = 0; column < matrix.Columns; column++)
                values.Add(unchecked((ulong)BitConverter.DoubleToInt64Bits(matrix.M[row, column])).ToString("x16", System.Globalization.CultureInfo.InvariantCulture));
            return string.Join(',', values);
        }

        Assert.Equal("none", Bits(new Matrix(new[,] { { double.NaN, 1.0 }, { 0.0, 1.0 } }).Inverse()));
        Assert.Equal("fff8000000000001,fff8000000000001,3fe0000000000000,0000000000000000",
            Bits(new Matrix(new[,] { { 1.0, 2.0 }, { BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000001)), 3.0 } }).Inverse()));
        Assert.Equal("0000000000000000,0000000000000000,0000000000000000,3fe0000000000000",
            Bits(new Matrix(new[,] { { double.PositiveInfinity, 1.0 }, { 1.0, 2.0 } }).Inverse()));
        Assert.Equal("fff8000000000000,fff8000000000000,0000000000000000,0000000000000000",
            Bits(new Matrix(new[,] { { 1.0, double.PositiveInfinity }, { 0.0, 1.0 } }).Inverse()));
        Assert.Equal("none", Bits(new Matrix(new[,] { { -0.0, 0.0 }, { 0.0, 1.0 } }).Inverse()));
        Assert.Equal("fff8000000000000,fff8000000000000,fff8000000000000,7ff0000000000000",
            Bits(new Matrix(new[,] { { BitConverter.Int64BitsToDouble(1), 0.0 }, { 0.0, BitConverter.Int64BitsToDouble(1) } }).Inverse()));
    }

    [Fact]
    public void Matrix_inverse_three_by_three_nonfinite_interactions_match_pinned_bits()
    {
        static string Bits(Matrix? matrix)
        {
            if (matrix is null) return "none";
            return string.Join(',', matrix.M.Cast<double>().Select(static value =>
                double.IsNaN(value) ? "nan" : unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16", System.Globalization.CultureInfo.InvariantCulture)));
        }

        var nan = BitConverter.Int64BitsToDouble(0x7ff8000000000000);
        var negativePayloadNan = BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000001));
        var positivePayloadNan = BitConverter.Int64BitsToDouble(0x7ff8000000000021);
        var subnormal = BitConverter.Int64BitsToDouble(1);
        var output = new[]
        {
            $"nan-middle-candidate={Bits(new Matrix(new[,] { { 1.0, 2.0, 0.0 }, { nan, 3.0, 1.0 }, { 6.0, 7.0, 2.0 } }).Inverse())}",
            $"negative-nan-payload-candidate={Bits(new Matrix(new[,] { { 2.0, 1.0, 0.0 }, { negativePayloadNan, 4.0, 1.0 }, { 1.0, 0.0, 3.0 } }).Inverse())}",
            $"all-nan-first-column={Bits(new Matrix(new[,] { { nan, 1.0, 2.0 }, { negativePayloadNan, 3.0, 4.0 }, { positivePayloadNan, 5.0, 6.0 } }).Inverse())}",
            $"multiple-infinities={Bits(new Matrix(new[,] { { double.PositiveInfinity, 1.0, 0.0 }, { 1.0, double.NegativeInfinity, 1.0 }, { 0.0, 1.0, 2.0 } }).Inverse())}",
            $"infinity-nan-mix={Bits(new Matrix(new[,] { { 1.0, double.PositiveInfinity, 2.0 }, { negativePayloadNan, 3.0, 1.0 }, { 4.0, 5.0, double.PositiveInfinity } }).Inverse())}",
            $"signed-zero-pivots={Bits(new Matrix(new[,] { { -0.0, 1.0, 0.0 }, { 0.0, -0.0, 1.0 }, { 0.0, 2.0, 3.0 } }).Inverse())}",
            $"subnormal-diagonal={Bits(new Matrix(new[,] { { subnormal, 0.0, 0.0 }, { 1.0, 1.0, 0.0 }, { 0.0, 0.0, subnormal } }).Inverse())}",
            $"nan-candidate-singular={Bits(new Matrix(new[,] { { 0.0, 1.0, 1.0 }, { 0.0, 2.0, 2.0 }, { nan, 0.0, 1.0 } }).Inverse())}"
        };
        var actual = string.Join('\n', output) + "\n";
#if DEBUG
        const string fixtureName = "nonfinite-3x3-debug.snap";
#else
        const string fixtureName = "nonfinite-3x3-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Matrix", fixtureName)).Replace("\r\n", "\n");
        Assert.True(fixture == actual, $"Pinned matrix output mismatch.\nExpected:\n{fixture}\nActual:\n{actual}");
    }

    [Fact]
    public void Matrix_inverse_four_by_four_nonfinite_interactions_match_pinned_bits()
    {
        static string Bits(Matrix? matrix)
        {
            if (matrix is null) return "none";
            return string.Join(',', matrix.M.Cast<double>().Select(static value =>
                double.IsNaN(value) ? "nan" : unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16", System.Globalization.CultureInfo.InvariantCulture)));
        }

        var nan = BitConverter.Int64BitsToDouble(0x7ff8000000000000);
        var negativePayloadNan = BitConverter.Int64BitsToDouble(unchecked((long)0xfff8000000000001));
        var positivePayloadNan = BitConverter.Int64BitsToDouble(0x7ff8000000000021);
        var subnormal = BitConverter.Int64BitsToDouble(1);
        var output = new[]
        {
            $"nan-later-pivots={Bits(new Matrix(new[,] { { 2.0, 1.0, 0.0, 1.0 }, { 1.0, nan, 2.0, 0.0 }, { 0.0, 1.0, 3.0, 1.0 }, { 1.0, 0.0, 1.0, 4.0 } }).Inverse())}",
            $"nan-all-candidate-row={Bits(new Matrix(new[,] { { 1.0, 0.0, 0.0, 0.0 }, { nan, 2.0, 1.0, 0.0 }, { negativePayloadNan, 1.0, 3.0, 1.0 }, { positivePayloadNan, 0.0, 1.0, 4.0 } }).Inverse())}",
            $"mixed-infinity-pivots={Bits(new Matrix(new[,] { { double.PositiveInfinity, 1.0, 0.0, 0.0 }, { 1.0, double.NegativeInfinity, 1.0, 0.0 }, { 0.0, 1.0, 2.0, 1.0 }, { 0.0, 0.0, 1.0, 3.0 } }).Inverse())}",
            $"infinity-after-nan-pivot={Bits(new Matrix(new[,] { { nan, 1.0, 0.0, 1.0 }, { negativePayloadNan, 2.0, 1.0, 0.0 }, { 1.0, 0.0, double.PositiveInfinity, 1.0 }, { 0.0, 1.0, 1.0, 4.0 } }).Inverse())}",
            $"subnormal-leading-pivot={Bits(new Matrix(new[,] { { subnormal, 0.0, 0.0, 0.0 }, { 1.0, 1.0, 0.0, 0.0 }, { 0.0, 0.0, subnormal, 0.0 }, { 0.0, 0.0, 0.0, 1.0 } }).Inverse())}",
            $"singular-after-nonfinite-candidate={Bits(new Matrix(new[,] { { 0.0, 1.0, 2.0, 3.0 }, { 0.0, 2.0, 4.0, 6.0 }, { nan, 1.0, 0.0, 1.0 }, { double.PositiveInfinity, 0.0, 1.0, 2.0 } }).Inverse())}"
        };
        var actual = string.Join('\n', output) + "\n";
#if DEBUG
        const string fixtureName = "nonfinite-4x4-debug.snap";
#else
        const string fixtureName = "nonfinite-4x4-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Matrix", fixtureName)).Replace("\r\n", "\n");
        Assert.True(fixture == actual, $"Pinned matrix output mismatch.\nExpected:\n{fixture}\nActual:\n{actual}");
    }

    [Fact]
    public void Matrix_inverse_outputs_through_1024_dimension_match_pinned_bits()
    {
        static string Bits(Matrix? matrix)
        {
            if (matrix is null) return "none";
            return string.Join(',', matrix.M.Cast<double>().Select(static value =>
                unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16", System.Globalization.CultureInfo.InvariantCulture)));
        }

        var dominant = new double[8, 8];
        for (var row = 0; row < 8; row++)
        for (var column = 0; column < 8; column++)
            dominant[row, column] = row == column ? 8.0 + row : (((row * 3 + column * 5) % 7) - 3.0) / 64.0;

        var pivoted = new double[8, 8];
        pivoted[0, 1] = 1.0;
        pivoted[1, 0] = 1.0;
        for (var index = 2; index < 8; index++) pivoted[index, index] = index + 1.0;

        var triangular = new double[8, 8];
        for (var row = 0; row < 8; row++)
        {
            triangular[row, row] = row + 1.0;
            for (var column = row + 1; column < 8; column++)
                triangular[row, column] = (row + 2 * column + 1.0) / 32.0;
        }

        var extremeValues = new[] { 1e-300, 1e300, 1e-200, 1e200, -1e-150, -1e150, 1e-100, 1e100 };
        var extreme = new double[8, 8];
        for (var index = 0; index < 8; index++) extreme[index, index] = extremeValues[index];

        var hilbert = new double[8, 8];
        for (var row = 0; row < 8; row++)
        for (var column = 0; column < 8; column++)
            hilbert[row, column] = 1.0 / (row + column + 1);

        var nearlyDependent = new double[8, 8];
        for (var row = 0; row < 8; row++)
        {
            nearlyDependent[row, row] = 1.0;
            for (var column = row + 1; column < 8; column++)
                nearlyDependent[row, column] = (((row * 5 + column * 3) % 7) - 3.0) / 128.0;
        }
        for (var column = 0; column < 8; column++) nearlyDependent[7, column] = 0.0;
        nearlyDependent[7, 6] = 1.0;
        nearlyDependent[7, 7] = 1e-12;

        var hilbert16 = new double[16, 16];
        for (var row = 0; row < 16; row++)
        for (var column = 0; column < 16; column++)
            hilbert16[row, column] = 1.0 / (row + column + 1);

        var dominant16 = new double[16, 16];
        for (var row = 0; row < 16; row++)
        for (var column = 0; column < 16; column++)
            dominant16[row, column] = row == column ? 16.0 + row : (((row * 11 + column * 7) % 17) - 8.0) / 256.0;

        var hilbert24 = new double[24, 24];
        for (var row = 0; row < 24; row++)
        for (var column = 0; column < 24; column++)
            hilbert24[row, column] = 1.0 / (row + column + 1);

        var dominant32 = new double[32, 32];
        for (var row = 0; row < 32; row++)
        for (var column = 0; column < 32; column++)
            dominant32[row, column] = row == column ? 32.0 + row : (((row * 13 + column * 17) % 31) - 15.0) / 512.0;

        var dominant48 = new double[48, 48];
        for (var row = 0; row < 48; row++)
        for (var column = 0; column < 48; column++)
            dominant48[row, column] = row == column ? 48.0 + row : (((row * 17 + column * 23) % 47) - 23.0) / 1024.0;

        var dominant64 = new double[64, 64];
        for (var row = 0; row < 64; row++)
        for (var column = 0; column < 64; column++)
            dominant64[row, column] = row == column ? 64.0 + row : (((row * 19 + column * 29) % 61) - 30.0) / 2048.0;

        var dominant96 = new double[96, 96];
        for (var row = 0; row < 96; row++)
        for (var column = 0; column < 96; column++)
            dominant96[row, column] = row == column ? 96.0 + row : (((row * 23 + column * 31) % 89) - 44.0) / 4096.0;

        var dominant128 = new double[128, 128];
        for (var row = 0; row < 128; row++)
        for (var column = 0; column < 128; column++)
            dominant128[row, column] = row == column ? 128.0 + row : (((row * 29 + column * 37) % 127) - 63.0) / 8192.0;

        var dominant192 = new double[192, 192];
        for (var row = 0; row < 192; row++)
        for (var column = 0; column < 192; column++)
            dominant192[row, column] = row == column ? 192.0 + row : (((row * 43 + column * 59) % 191) - 95.0) / 8192.0;

        var dominant256 = new double[256, 256];
        for (var row = 0; row < 256; row++)
        for (var column = 0; column < 256; column++)
            dominant256[row, column] = row == column ? 256.0 + row : (((row * 47 + column * 61) % 251) - 125.0) / 16384.0;

        var dominant512 = new double[512, 512];
        for (var row = 0; row < 512; row++)
        for (var column = 0; column < 512; column++)
            dominant512[row, column] = row == column ? 512.0 + row : (((row * 83 + column * 109) % 509) - 254.0) / 32768.0;

        var dominant513 = new double[513, 513];
        for (var row = 0; row < 513; row++)
        for (var column = 0; column < 513; column++)
            dominant513[row, column] = row == column ? 513.0 + row : (((row * 89 + column * 113) % 511) - 255.0) / 65536.0;

        var dominant600 = new double[600, 600];
        for (var row = 0; row < 600; row++)
        for (var column = 0; column < 600; column++)
            dominant600[row, column] = row == column ? 600.0 + row : (((row * 97 + column * 127) % 599) - 299.0) / 131072.0;

        var dominant608 = new double[608, 608];
        for (var row = 0; row < 608; row++)
        for (var column = 0; column < 608; column++)
            dominant608[row, column] = row == column ? 608.0 + row : (((row * 101 + column * 131) % 607) - 303.0) / 262144.0;

        var dominant768 = new double[768, 768];
        for (var row = 0; row < 768; row++)
        for (var column = 0; column < 768; column++)
            dominant768[row, column] = row == column ? 768.0 + row : (((row * 113 + column * 139) % 761) - 380.0) / 524288.0;

        var dominant1024 = new double[1024, 1024];
        for (var row = 0; row < 1024; row++)
        for (var column = 0; column < 1024; column++)
            dominant1024[row, column] = row == column ? 1024.0 + row : (((row * 127 + column * 151) % 1021) - 510.0) / 1048576.0;

        var output = new[]
        {
            $"diagonally-dominant={Bits(new Matrix(dominant).Inverse())}",
            $"row-pivot={Bits(new Matrix(pivoted).Inverse())}",
            $"upper-triangular={Bits(new Matrix(triangular).Inverse())}",
            $"extreme-finite-diagonal={Bits(new Matrix(extreme).Inverse())}",
            $"hilbert-8={Bits(new Matrix(hilbert).Inverse())}",
            $"nearly-dependent-rows={Bits(new Matrix(nearlyDependent).Inverse())}",
            $"hilbert-16={Bits(new Matrix(hilbert16).Inverse())}",
            $"diagonally-dominant-16={Bits(new Matrix(dominant16).Inverse())}",
            $"hilbert-24={Bits(new Matrix(hilbert24).Inverse())}",
            $"diagonally-dominant-32={Bits(new Matrix(dominant32).Inverse())}",
            $"diagonally-dominant-48={Bits(new Matrix(dominant48).Inverse())}",
            $"diagonally-dominant-64={Bits(new Matrix(dominant64).Inverse())}",
            $"diagonally-dominant-96={Bits(new Matrix(dominant96).Inverse())}",
            $"diagonally-dominant-128={Bits(new Matrix(dominant128).Inverse())}",
            $"diagonally-dominant-192={Bits(new Matrix(dominant192).Inverse())}",
            $"diagonally-dominant-256={Bits(new Matrix(dominant256).Inverse())}",
            $"diagonally-dominant-512={Bits(new Matrix(dominant512).Inverse())}",
            $"diagonally-dominant-513={Bits(new Matrix(dominant513).Inverse())}",
            $"diagonally-dominant-600={Bits(new Matrix(dominant600).Inverse())}",
            $"diagonally-dominant-608={Bits(new Matrix(dominant608).Inverse())}",
            $"diagonally-dominant-768={Bits(new Matrix(dominant768).Inverse())}",
            $"diagonally-dominant-1024={Bits(new Matrix(dominant1024).Inverse())}"
        };
        var actual = string.Join('\n', output) + "\n";
#if DEBUG
        const string fixtureName = "large-finite-debug.snap";
#else
        const string fixtureName = "large-finite-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Matrix", fixtureName)).Replace("\r\n", "\n");
        Assert.True(fixture == actual, $"Pinned matrix output mismatch.\nExpected:\n{fixture}\nActual:\n{actual}");
    }

    [Fact]
    public void Matrix_debug_float_format_uses_rust_away_from_zero_decimal_ties()
    {
        Assert.Equal("Matrix([\n    [100000000000000.13],\n])", new Matrix(new[,] { { 100000000000000.125 } }).ToString());
        Assert.Equal("Matrix([\n    [-100000000000000.13],\n])", new Matrix(new[,] { { -100000000000000.125 } }).ToString());
        Assert.Equal("Matrix([\n    [1e-6, 1e-5, 0.0001, 1000000000000000.0, 1e16, 1e17],\n])",
            new Matrix(new[,] { { 1e-6, 1e-5, 1e-4, 1e15, 1e16, 1e17 } }).ToString());
    }

    [Fact]
    public void Perspective_transform_maps_all_four_corners_and_inverts_points()
    {
        var src = new[] { new PointF64(0,0),new(1,0),new(1,1),new(0,1) };
        var dst = new[] { new PointF64(2,3),new(5,4),new(4,8),new(1,6) };
        var transform = PerspectiveTransform.FromPointF64(src,dst);
        Assert.Equal("[1.9285714286, -1.0714285714, 2.0, 0.1428571429, 2.5714285714, 3.0, -0.2142857143, -0.0714285714]",transform.PrintCoeffs());
        for(var i=0;i<4;i++)
        {
            var actual=transform.Transform(src[i]);
            Assert.InRange(Math.Abs(actual.X-dst[i].X),0,1e-8);
            Assert.InRange(Math.Abs(actual.Y-dst[i].Y),0,1e-8);
            var back=transform.TransformInverse(actual);
            Assert.InRange(Math.Abs(back.X-src[i].X),0,1e-8);
            Assert.InRange(Math.Abs(back.Y-src[i].Y),0,1e-8);
        }
    }

    [Fact]
    public void Perspective_transform_debug_and_nonfinite_rounding_match_rust_float_behavior()
    {
        Assert.Equal("[0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0]",new PerspectiveTransform().PrintCoeffs());

        var corners=new[]{new PointF64(0,0),new(1,0),new(1,1),new(0,1)};
        Assert.Equal("[1.0, 0.0, -0.0, 0.0, 1.0, 0.0, 0.0, 0.0]",
            PerspectiveTransform.FromPointF64(corners,corners).PrintCoeffs());

        var nonfinite=new PerspectiveTransform(
            [double.NaN,0, 1,0, 1,1, 0,1],
            [0,0, 1,0, 1,1, 0,1]);
        Assert.Contains("NaN",nonfinite.PrintCoeffs());
        var transformed=nonfinite.Transform(new(0.5,0.5));
        Assert.True(double.IsNaN(transformed.X)||double.IsNaN(transformed.Y));
    }

    [Fact]
    public void Perspective_transform_degenerate_and_skinny_quadrilaterals_match_full_pinned_outputs()
    {
        PointF64[] destination = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        PointF64[][] sources =
        [
            [new(0, 0), new(1, 0), new(2, 0), new(3, 0)],
            [new(0, 0), new(0, 0), new(1, 1), new(0, 1)],
            [new(0, 0), new(1, 0), new(1, 1e-12), new(0, 1e-12)],
            [new(0, 0), new(1, 0), new(1, 1e-14), new(0, 1e-14)],
            [new(0, 0), new(1, 0), new(1, 1e-15), new(0, 1e-15)],
            [new(0, 0), new(1, 0), new(1, 1e-16), new(0, 1e-16)]
        ];
        string[] coefficients =
        [
            "[1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0]",
            "[1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0]",
            "[1.0, -0.0017089844, 0.0, -0.0, 999999999999.996, 0.0, 0.0, -0.0024414063]",
            "[1.0, -0.03125, 0.0, -0.0, 100000000000000.13, 0.0, -0.0, 0.0625]",
            "[1.0, 0.25, 0.0, -0.0, 1000000000000001.0, -0.0, 0.0, 0.0]",
            "[1.0, 0.0, -0.0, 0.0, 1.0000000000000008e16, 0.0, 0.0, 2.0]"
        ];
        string[] pointBits =
        [
            "3fe0000000000000|3fe0000000000000",
            "3fe0000000000000|3fe0000000000000",
            "3fdffbfebf9be048|425d23afc8f1ec73",
            "3fde0f83e0f83e10|42c60c6115e0f846",
            "3fe4000000000000|42fc6bf526340008",
            "3fd0000000000000|4321c37937e08004"
        ];

        for (var i = 0; i < sources.Length; i++)
        {
            var transform = PerspectiveTransform.FromPointF64(sources[i], destination);
            Assert.Equal(coefficients[i], transform.PrintCoeffs());
            var point = transform.Transform(new(0.5, 0.5));
            var bits = $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}";
            Assert.Equal(pointBits[i], bits);
        }
    }

    [Fact]
    public void Perspective_transform_extreme_finite_coordinates_match_pinned_bits()
    {
        PointF64[] unit = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        PointF64[] large = [new(0, 0), new(1e150, 0), new(1e150, 1e150), new(0, 1e150)];
        PointF64[] translated = [
            new(1e150, 1e150), new(1e150 + 1e140, 1e150),
            new(1e150 + 1e140, 1e150 + 1e140), new(1e150, 1e150 + 1e140)];
        PointF64[] tiny = [new(0, 0), new(1e-150, 0), new(1e-150, 1e-150), new(0, 1e-150)];
        var cases = new[]
        {
            (Name: "large-source", Source: large, Destination: unit, Point: new PointF64(5e149, 5e149), Coefficients: "[0.0, 0.0, -0.0, -0.0, 0.0, -0.0, 0.0, 0.0]", Bits: "0000000000000000|0000000000000000"),
            (Name: "translated-source", Source: translated, Destination: unit, Point: new PointF64(1e150 + 5e139, 1e150 + 5e139), Coefficients: "[0.0, -0.0, 2.1322231293, 0.0, -0.0, -2.7904605865, 0.0, -0.0]", Bits: "40010ecb0000f23c|c00652dcfffe5b18"),
            (Name: "large-destination", Source: unit, Destination: large, Point: new PointF64(0.5, 0.5), Coefficients: "[9.999999999999973e149, -1.9984014443252815e135, -4.440892098500626e134, -3.3306690738754694e134, 9.999999999999973e149, 5.551115123125783e134, -0.0, -0.0]", Bits: "5f038d352e509690|5f038d352e5096a4"),
            (Name: "tiny-source", Source: tiny, Destination: unit, Point: new PointF64(5e-151, 5e-151), Coefficients: "[9.999999999999973e149, -1.0902580864434103e135, 0.0, -3.6341936214780345e134, 9.999999999999973e149, 0.0, 1.8170968107390172e134, -2.3622258539607224e135]", Bits: "3fdfffffffffffe7|3fdfffffffffffee")
        };

        foreach (var item in cases)
        {
            var transform = PerspectiveTransform.FromPointF64(item.Source, item.Destination);
            Assert.Equal(item.Coefficients, transform.PrintCoeffs());
            var point = transform.Transform(item.Point);
            var bits = $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}";
            Assert.Equal(item.Bits, bits);
        }
    }

    [Fact]
    public void Perspective_transform_near_singular_inputs_match_pinned_bits()
    {
        PointF64[] unit = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        PointF64[] skinnyDestination = [new(0, 0), new(1, 0), new(1, 1e-14), new(0, 1e-14)];
        PointF64[] nearlyCollinearSource = [new(0, 0), new(1, 0), new(2, 1e-13), new(0, 1e-13)];
        PointF64[] translatedDestination = [
            new(1e150, 1e150), new(1e150 + 1e140, 1e150),
            new(1e150 + 1e140, 1e150 + 1e140), new(1e150, 1e150 + 1e140)];

        var cases = new[]
        {
            (Name: "destination-near-singular", Source: unit, Destination: skinnyDestination, Point: new PointF64(0.5, 0.5),
                Coefficients: "[2199023255552.0, 0.0, -0.0, -0.0, 0.015625, -0.0078125, 2199023255552.0, 0.0]", Bits: "3fefffffffffe000|0000000000000000"),
            (Name: "source-near-collinear", Source: nearlyCollinearSource, Destination: unit, Point: new PointF64(0.5, 5e-14),
                Coefficients: "[1.0, -0.00390625, -0.0, 0.0, 19999999999999.99, -0.0, 0.0, 9999999999999.992]", Bits: "3fd5555555555554|3fe5555555555554"),
            (Name: "translated-destination", Source: unit, Destination: translatedDestination, Point: new PointF64(0.5, 0.5),
                Coefficients: "[-1.7800753145277586e151, 2.8000004233409053e151, 9.999999999999998e149, -3.380072987321497e151, 2.4000103029959602e151, 1.0000000007497943e150, -4.5451206419, 19.5515976431]", Bits: "5f0c0cc4b2f0a9f7|df01efa244ba63c5")
        };

        foreach (var item in cases)
        {
            var transform = PerspectiveTransform.FromPointF64(item.Source, item.Destination);
            Assert.Equal(item.Coefficients, transform.PrintCoeffs());
            var point = transform.Transform(item.Point);
            var bits = $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}";
            Assert.Equal(item.Bits, bits);
        }
    }

    [Fact]
    public void Perspective_transform_near_zero_projective_denominators_match_pinned_bits()
    {
        PointF64[] source = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        const double g = -0.4999995;
        var firstDenominator = 1.0 + g;
        var cornerDenominator = 1.0 + 2.0 * g;
        PointF64[] destination = [
            new(0, 0), new(1.0 / firstDenominator, 0),
            new(1.0 / cornerDenominator, 1.0 / cornerDenominator),
            new(0, 1.0 / firstDenominator)];
        var transform = PerspectiveTransform.FromPointF64(source, destination);
        Assert.Equal("[1.0009667585, -0.0002371039, -0.0001288299, 0.000296341, 0.9999676551, 0.000201075, -0.4996621955, -0.500304362]", transform.PrintCoeffs());

        var positive = transform.Transform(new(1, 1));
        Assert.Equal("40dd380257ffbf9e|40dd36fe8c33dc38",
            $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(positive.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(positive.Y)):x16}");
        var positiveBack = transform.TransformInverse(positive);
        Assert.Equal("3ff0002522ca5dfe|3fefff2dbdd9b7d8",
            $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(positiveBack.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(positiveBack.Y)):x16}");
        var negative = transform.Transform(new(1.0001, 1.0001));
        Assert.Equal("c0cd5df1ca6aa0bc|c0cd5cec9d145cde",
            $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(negative.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(negative.Y)):x16}");
        var negativeBack = transform.TransformInverse(negative);
        Assert.Equal("3ff0008df45a2fe1|3fefffff46ce42cb",
            $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(negativeBack.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(negativeBack.Y)):x16}");
    }

    [Fact]
    public void Perspective_transform_exact_horizon_matches_rust_ieee_outputs()
    {
        PointF64[] source = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        PointF64[] destination = [new(0, 0), new(4.0 / 3.0, 0), new(4.0 / 3.0, 4.0 / 3.0), new(0, 1)];
        var transform = PerspectiveTransform.FromPointF64(source, destination);
        Assert.Equal("[1.0, -0.0, 0.0, 0.0, 1.0, -0.0, -0.25, -0.0]", transform.PrintCoeffs());
        var cases = new[]
        {
            (new PointF64(4.0 - Math.ScaleB(1.0, -49), 0.25), "433ffffffffffffc|4300000000000000", "400ffffffffffffc|3fd0000000000000"),
            (new PointF64(4.0, 0.25), "7ff0000000000000|7ff0000000000000", "fff8000000000000|fff8000000000000"),
            (new PointF64(4.0 + Math.ScaleB(1.0, -49), 0.25), "c340000000000002|c300000000000000", "4010000000000002|3fd0000000000000")
        };

        foreach (var (point, expectedForward, expectedInverse) in cases)
        {
            var forward = transform.Transform(point);
            var forwardBits = $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(forward.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(forward.Y)):x16}";
            Assert.Equal(expectedForward, forwardBits);
            var inverse = transform.TransformInverse(forward);
            var inverseBits = $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(inverse.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(inverse.Y)):x16}";
            Assert.Equal(expectedInverse, inverseBits);
        }

        var inverseCases = new[]
        {
            (new PointF64(-4.0 - Math.ScaleB(1.0, -49), 0.25), "4340000000000002|c300000000000000"),
            (new PointF64(-4.0, 0.25), "fff0000000000000|7ff0000000000000"),
            (new PointF64(-4.0 + Math.ScaleB(1.0, -49), 0.25), "c33ffffffffffffc|4300000000000000")
        };
        foreach (var (point, expectedBits) in inverseCases)
        {
            var inverse = transform.TransformInverse(point);
            var actualBits = $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(inverse.X)):x16}|{unchecked((ulong)BitConverter.DoubleToInt64Bits(inverse.Y)):x16}";
            Assert.Equal(expectedBits, actualBits);
        }
    }

    [Fact]
    public void Perspective_denominator_overflow_cancellation_matches_pinned_rust()
    {
        static string Encode(double value) => double.IsNaN(value)
            ? "nan"
            : $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(value)):x16}";

        static string PointBits(PointF64 point) =>
            $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16},{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}";

        PointF64[] source = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        PointF64[] destination = [new(0, 0), new(1, 0), new(2, 1), new(0, 2)];
        var transform = PerspectiveTransform.FromPointF64(source, destination);
        var lines = new List<string>();
        foreach (var (index, point) in new[]
        {
            new PointF64(double.MaxValue, -double.MaxValue),
            new PointF64(double.MaxValue, double.MaxValue),
            new PointF64(-double.MaxValue, double.MaxValue),
            new PointF64(-double.MaxValue, -double.MaxValue)
        }.Select((point, index) => (index, point)))
        {
            var result = transform.Transform(point);
            lines.Add($"overflow-cancel-{index:00}|coeffs={transform.PrintCoeffs()}|point={PointBits(point)}|forward={Encode(result.X)},{Encode(result.Y)}");
        }
        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "perspective-overflow-cancel-debug.snap";
#else
        const string fixtureName = "perspective-overflow-cancel-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Transforms", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Perspective_overflow_cancellation_matches_additional_pinned_coefficient_sets()
    {
        static string Encode(double value) => double.IsNaN(value)
            ? "nan"
            : $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(value)):x16}";

        static string PointBits(PointF64 point) =>
            $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16},{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}";

        PointF64[] source = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        PointF64[][] destinations =
        [
            [new(0, 0), new(2, 0), new(2, 1), new(0, 2)],
            [new(0, 0), new(1, 0), new(2, 2), new(0, 2)],
            [new(0, 0), new(1, 0), new(1, 2), new(0, 1)],
            [new(-3, 2), new(7, -4), new(5, 9), new(-2, 11)],
            [new(0, 0), new(1, 0), new(1, 1), new(0, 0.0000001)],
            [new(0, 0), new(4, 1), new(3, 5), new(-1, 3)]
        ];
        PointF64[] points =
        [
            new(double.MaxValue, -double.MaxValue),
            new(double.MaxValue, double.MaxValue),
            new(-double.MaxValue, double.MaxValue),
            new(-double.MaxValue, -double.MaxValue)
        ];
        var lines = new List<string>();
        for (var caseIndex = 0; caseIndex < destinations.Length; caseIndex++)
        {
            var transform = PerspectiveTransform.FromPointF64(source, destinations[caseIndex]);
            for (var pointIndex = 0; pointIndex < points.Length; pointIndex++)
            {
                var point = points[pointIndex];
                var forward = transform.Transform(point);
                var inverse = transform.TransformInverse(point);
                lines.Add($"overflow-coeff-cancel-{caseIndex:00}-{pointIndex:00}|coeffs={transform.PrintCoeffs()}|point={PointBits(point)}|forward={Encode(forward.X)},{Encode(forward.Y)}|inverse={Encode(inverse.X)},{Encode(inverse.Y)}");
            }
        }
        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "perspective-overflow-coefficients-debug.snap";
#else
        const string fixtureName = "perspective-overflow-coefficients-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Transforms", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Seeded_general_quadrilaterals_match_pinned_forward_inverse_and_coefficient_outputs()
    {
        static ulong Next(ref ulong state)
        {
            state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
            return state;
        }

        static PointF64[] Quad(ref ulong state)
        {
            var x = ((int)(Next(ref state) % 2001) - 1000) / 8.0;
            var y = ((int)(Next(ref state) % 2001) - 1000) / 8.0;
            var width = 32.0 + Next(ref state) % 128;
            var height = 32.0 + Next(ref state) % 128;
            var j1 = ((int)(Next(ref state) % 17) - 8) / 16.0;
            var j2 = ((int)(Next(ref state) % 17) - 8) / 16.0;
            var j3 = ((int)(Next(ref state) % 17) - 8) / 16.0;
            var j4 = ((int)(Next(ref state) % 17) - 8) / 16.0;
            return [new(x, y), new(x + width, y + j1), new(x + width + j2, y + height + j3), new(x + j4, y + height)];
        }

        static string PointBits(PointF64 point) =>
            $"{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.X)):x16},{unchecked((ulong)BitConverter.DoubleToInt64Bits(point.Y)):x16}";
        static string PointsBits(IEnumerable<PointF64> points) => string.Join(';', points.Select(PointBits));

        var state = 0x5052_5350_4354_5631UL;
        var lines = new List<string>(256);
        for (var caseIndex = 0; caseIndex < 256; caseIndex++)
        {
            var source = Quad(ref state);
            var destination = Quad(ref state);
            var transform = PerspectiveTransform.FromPointF64(source, destination);
            PointF64[] queries =
            [
                source[0], source[1], source[2], source[3],
                new((source[0].X + source[1].X + source[2].X + source[3].X) / 4.0,
                    (source[0].Y + source[1].Y + source[2].Y + source[3].Y) / 4.0),
                new(source[0].X * 0.125 + source[1].X * 0.25 + source[2].X * 0.375 + source[3].X * 0.25,
                    source[0].Y * 0.125 + source[1].Y * 0.25 + source[2].Y * 0.375 + source[3].Y * 0.25),
            ];
            var forward = queries.Select(transform.Transform).ToArray();
            var roundtrip = forward.Select(transform.TransformInverse).ToArray();
            var inverse = destination.Select(transform.TransformInverse).ToArray();
            var reverse = inverse.Select(transform.Transform).ToArray();
            lines.Add($"random-quad={caseIndex:000}|src={PointsBits(source)}|dst={PointsBits(destination)}|coeffs={transform.PrintCoeffs()}|forward={PointsBits(forward)}|roundtrip={PointsBits(roundtrip)}|inverse={PointsBits(inverse)}|reverse={PointsBits(reverse)}");
        }

        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string fixtureName = "perspective-random-debug.snap";
#else
        const string fixtureName = "perspective-random-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Transforms", fixtureName)).Replace("\r\n", "\n");
        if (fixture != actual)
        {
            var expectedLines = fixture.Split('\n');
            var actualLines = actual.Split('\n');
            var first = 0;
            while (first < Math.Min(expectedLines.Length, actualLines.Length) && expectedLines[first] == actualLines[first]) first++;
            Assert.Fail($"Perspective differential differs at line {first + 1}: Rust [{expectedLines.ElementAtOrDefault(first)}], .NET [{actualLines.ElementAtOrDefault(first)}]");
        }

        var scenarios = new[]
        {
            (Name: "origin", SourceX: 0.0, SourceY: 0.0, SourceScale: 1.0, DestinationX: 0.0, DestinationY: 0.0, DestinationScale: 1.0, Epsilon: Math.ScaleB(1.0,-32)),
            (Name: "source-2p20", SourceX: Math.ScaleB(1.0,20), SourceY: -Math.ScaleB(1.0,20), SourceScale: 16.0, DestinationX: 0.0, DestinationY: 0.0, DestinationScale: 1.0, Epsilon: Math.ScaleB(1.0,-32)),
            (Name: "source-2p32", SourceX: Math.ScaleB(1.0,32), SourceY: -Math.ScaleB(1.0,32), SourceScale: Math.ScaleB(1.0,16), DestinationX: 0.0, DestinationY: 0.0, DestinationScale: 1.0, Epsilon: Math.ScaleB(1.0,-32)),
            (Name: "source-dest-2p40", SourceX: Math.ScaleB(1.0,40), SourceY: -Math.ScaleB(1.0,40), SourceScale: Math.ScaleB(1.0,24), DestinationX: Math.ScaleB(1.0,20), DestinationY: -Math.ScaleB(1.0,20), DestinationScale: Math.ScaleB(1.0,8), Epsilon: Math.ScaleB(1.0,-32)),
            (Name: "negative-source-large-dest", SourceX: -Math.ScaleB(1.0,40), SourceY: Math.ScaleB(1.0,40), SourceScale: Math.ScaleB(1.0,24), DestinationX: Math.ScaleB(1.0,40), DestinationY: -Math.ScaleB(1.0,40), DestinationScale: Math.ScaleB(1.0,24), Epsilon: Math.ScaleB(1.0,-32)),
            (Name: "source-dest-2p52", SourceX: Math.ScaleB(1.0,52), SourceY: -Math.ScaleB(1.0,52), SourceScale: 16.0, DestinationX: Math.ScaleB(1.0,52), DestinationY: -Math.ScaleB(1.0,52), DestinationScale: 16.0, Epsilon: 1.0/16.0),
            (Name: "negative-source-dest-2p52", SourceX: -Math.ScaleB(1.0,52), SourceY: Math.ScaleB(1.0,52), SourceScale: 16.0, DestinationX: -Math.ScaleB(1.0,52), DestinationY: Math.ScaleB(1.0,52), DestinationScale: 16.0, Epsilon: 1.0/16.0),
            (Name: "source-dest-2p53", SourceX: Math.ScaleB(1.0,53), SourceY: -Math.ScaleB(1.0,53), SourceScale: 64.0, DestinationX: Math.ScaleB(1.0,53), DestinationY: -Math.ScaleB(1.0,53), DestinationScale: 64.0, Epsilon: 1.0/32.0),
            (Name: "negative-source-dest-2p53", SourceX: -Math.ScaleB(1.0,53), SourceY: Math.ScaleB(1.0,53), SourceScale: 64.0, DestinationX: -Math.ScaleB(1.0,53), DestinationY: Math.ScaleB(1.0,53), DestinationScale: 64.0, Epsilon: 1.0/32.0),
            (Name: "source-dest-2p54", SourceX: Math.ScaleB(1.0,54), SourceY: -Math.ScaleB(1.0,54), SourceScale: 128.0, DestinationX: Math.ScaleB(1.0,54), DestinationY: -Math.ScaleB(1.0,54), DestinationScale: 128.0, Epsilon: 1.0/64.0),
            (Name: "negative-source-dest-2p54", SourceX: -Math.ScaleB(1.0,54), SourceY: Math.ScaleB(1.0,54), SourceScale: 128.0, DestinationX: -Math.ScaleB(1.0,54), DestinationY: Math.ScaleB(1.0,54), DestinationScale: 128.0, Epsilon: 1.0/64.0),
            (Name: "source-dest-2p60", SourceX: Math.ScaleB(1.0,60), SourceY: -Math.ScaleB(1.0,60), SourceScale: Math.ScaleB(1.0,12), DestinationX: Math.ScaleB(1.0,60), DestinationY: -Math.ScaleB(1.0,60), DestinationScale: Math.ScaleB(1.0,12), Epsilon: 1.0/16.0),
            (Name: "negative-source-dest-2p60", SourceX: -Math.ScaleB(1.0,60), SourceY: Math.ScaleB(1.0,60), SourceScale: Math.ScaleB(1.0,12), DestinationX: -Math.ScaleB(1.0,60), DestinationY: Math.ScaleB(1.0,60), DestinationScale: Math.ScaleB(1.0,12), Epsilon: 1.0/16.0),
            (Name: "source-dest-2p62", SourceX: Math.ScaleB(1.0,62), SourceY: -Math.ScaleB(1.0,62), SourceScale: Math.ScaleB(1.0,14), DestinationX: Math.ScaleB(1.0,62), DestinationY: -Math.ScaleB(1.0,62), DestinationScale: Math.ScaleB(1.0,14), Epsilon: 1.0/16.0),
            (Name: "negative-source-dest-2p62", SourceX: -Math.ScaleB(1.0,62), SourceY: Math.ScaleB(1.0,62), SourceScale: Math.ScaleB(1.0,14), DestinationX: -Math.ScaleB(1.0,62), DestinationY: Math.ScaleB(1.0,62), DestinationScale: Math.ScaleB(1.0,14), Epsilon: 1.0/16.0),
            (Name: "source-dest-2p63", SourceX: Math.ScaleB(1.0,63), SourceY: -Math.ScaleB(1.0,63), SourceScale: Math.ScaleB(1.0,15), DestinationX: Math.ScaleB(1.0,63), DestinationY: -Math.ScaleB(1.0,63), DestinationScale: Math.ScaleB(1.0,15), Epsilon: 1.0/16.0),
            (Name: "negative-source-dest-2p63", SourceX: -Math.ScaleB(1.0,63), SourceY: Math.ScaleB(1.0,63), SourceScale: Math.ScaleB(1.0,15), DestinationX: -Math.ScaleB(1.0,63), DestinationY: Math.ScaleB(1.0,63), DestinationScale: Math.ScaleB(1.0,15), Epsilon: 1.0/16.0),
            (Name: "source-dest-2p100", SourceX: Math.ScaleB(1.0,100), SourceY: -Math.ScaleB(1.0,100), SourceScale: Math.ScaleB(1.0,48), DestinationX: Math.ScaleB(1.0,100), DestinationY: -Math.ScaleB(1.0,100), DestinationScale: Math.ScaleB(1.0,48), Epsilon: 1.0),
            (Name: "negative-source-dest-2p100", SourceX: -Math.ScaleB(1.0,100), SourceY: Math.ScaleB(1.0,100), SourceScale: Math.ScaleB(1.0,48), DestinationX: -Math.ScaleB(1.0,100), DestinationY: Math.ScaleB(1.0,100), DestinationScale: Math.ScaleB(1.0,48), Epsilon: 1.0),
            (Name: "source-dest-2p200", SourceX: Math.ScaleB(1.0,200), SourceY: -Math.ScaleB(1.0,200), SourceScale: Math.ScaleB(1.0,148), DestinationX: Math.ScaleB(1.0,200), DestinationY: -Math.ScaleB(1.0,200), DestinationScale: Math.ScaleB(1.0,148), Epsilon: 1.0),
            (Name: "negative-source-dest-2p200", SourceX: -Math.ScaleB(1.0,200), SourceY: Math.ScaleB(1.0,200), SourceScale: Math.ScaleB(1.0,148), DestinationX: -Math.ScaleB(1.0,200), DestinationY: Math.ScaleB(1.0,200), DestinationScale: Math.ScaleB(1.0,148), Epsilon: 1.0),
            (Name: "source-2p100-dest-2p200", SourceX: Math.ScaleB(1.0,100), SourceY: -Math.ScaleB(1.0,100), SourceScale: Math.ScaleB(1.0,48), DestinationX: Math.ScaleB(1.0,200), DestinationY: -Math.ScaleB(1.0,200), DestinationScale: Math.ScaleB(1.0,148), Epsilon: 1.0),
            (Name: "source-2p200-dest-2p100", SourceX: Math.ScaleB(1.0,200), SourceY: -Math.ScaleB(1.0,200), SourceScale: Math.ScaleB(1.0,148), DestinationX: Math.ScaleB(1.0,100), DestinationY: -Math.ScaleB(1.0,100), DestinationScale: Math.ScaleB(1.0,48), Epsilon: 1.0),
            (Name: "source-dest-2p500", SourceX: Math.ScaleB(1.0,500), SourceY: -Math.ScaleB(1.0,500), SourceScale: Math.ScaleB(1.0,448), DestinationX: Math.ScaleB(1.0,500), DestinationY: -Math.ScaleB(1.0,500), DestinationScale: Math.ScaleB(1.0,448), Epsilon: 1.0),
            (Name: "negative-source-dest-2p500", SourceX: -Math.ScaleB(1.0,500), SourceY: Math.ScaleB(1.0,500), SourceScale: Math.ScaleB(1.0,448), DestinationX: -Math.ScaleB(1.0,500), DestinationY: Math.ScaleB(1.0,500), DestinationScale: Math.ScaleB(1.0,448), Epsilon: 1.0),
            (Name: "source-dest-2p900", SourceX: Math.ScaleB(1.0,900), SourceY: -Math.ScaleB(1.0,900), SourceScale: Math.ScaleB(1.0,848), DestinationX: Math.ScaleB(1.0,900), DestinationY: -Math.ScaleB(1.0,900), DestinationScale: Math.ScaleB(1.0,848), Epsilon: 1.0),
            (Name: "source-2p500-dest-2p900", SourceX: Math.ScaleB(1.0,500), SourceY: -Math.ScaleB(1.0,500), SourceScale: Math.ScaleB(1.0,448), DestinationX: Math.ScaleB(1.0,900), DestinationY: -Math.ScaleB(1.0,900), DestinationScale: Math.ScaleB(1.0,848), Epsilon: 1.0),
            (Name: "source-2p900-dest-2p500", SourceX: Math.ScaleB(1.0,900), SourceY: -Math.ScaleB(1.0,900), SourceScale: Math.ScaleB(1.0,848), DestinationX: Math.ScaleB(1.0,500), DestinationY: -Math.ScaleB(1.0,500), DestinationScale: Math.ScaleB(1.0,448), Epsilon: 1.0),
            (Name: "source-dest-2p1000", SourceX: Math.ScaleB(1.0,1000), SourceY: -Math.ScaleB(1.0,1000), SourceScale: Math.ScaleB(1.0,948), DestinationX: Math.ScaleB(1.0,1000), DestinationY: -Math.ScaleB(1.0,1000), DestinationScale: Math.ScaleB(1.0,948), Epsilon: 1.0),
            (Name: "negative-source-dest-2p1000", SourceX: -Math.ScaleB(1.0,1000), SourceY: Math.ScaleB(1.0,1000), SourceScale: Math.ScaleB(1.0,948), DestinationX: -Math.ScaleB(1.0,1000), DestinationY: Math.ScaleB(1.0,1000), DestinationScale: Math.ScaleB(1.0,948), Epsilon: 1.0),
            (Name: "source-unit-dest-subnormal", SourceX: 0.0, SourceY: 0.0, SourceScale: 1.0, DestinationX: 0.0, DestinationY: 0.0, DestinationScale: Math.ScaleB(1.0,-1070), Epsilon: 1.0/16.0),
            (Name: "source-subnormal-dest-unit", SourceX: 0.0, SourceY: 0.0, SourceScale: Math.ScaleB(1.0,-1070), DestinationX: 0.0, DestinationY: 0.0, DestinationScale: 1.0, Epsilon: 1.0/16.0),
            (Name: "source-dest-2p1020", SourceX: Math.ScaleB(1.0,1020), SourceY: -Math.ScaleB(1.0,1020), SourceScale: Math.ScaleB(1.0,968), DestinationX: Math.ScaleB(1.0,1020), DestinationY: -Math.ScaleB(1.0,1020), DestinationScale: Math.ScaleB(1.0,968), Epsilon: 1.0),
            (Name: "negative-source-dest-2p1020", SourceX: -Math.ScaleB(1.0,1020), SourceY: Math.ScaleB(1.0,1020), SourceScale: Math.ScaleB(1.0,968), DestinationX: -Math.ScaleB(1.0,1020), DestinationY: Math.ScaleB(1.0,1020), DestinationScale: Math.ScaleB(1.0,968), Epsilon: 1.0),
            (Name: "source-2p900-dest-2p1020", SourceX: Math.ScaleB(1.0,900), SourceY: -Math.ScaleB(1.0,900), SourceScale: Math.ScaleB(1.0,848), DestinationX: Math.ScaleB(1.0,1020), DestinationY: -Math.ScaleB(1.0,1020), DestinationScale: Math.ScaleB(1.0,968), Epsilon: 1.0),
            (Name: "source-2p1020-dest-2p900", SourceX: Math.ScaleB(1.0,1020), SourceY: -Math.ScaleB(1.0,1020), SourceScale: Math.ScaleB(1.0,968), DestinationX: Math.ScaleB(1.0,900), DestinationY: -Math.ScaleB(1.0,900), DestinationScale: Math.ScaleB(1.0,848), Epsilon: 1.0),
            (Name: "source-dest-near-f64-max", SourceX: double.MaxValue * 0.75, SourceY: -double.MaxValue * 0.75, SourceScale: Math.ScaleB(1.0,970), DestinationX: double.MaxValue * 0.75, DestinationY: -double.MaxValue * 0.75, DestinationScale: Math.ScaleB(1.0,970), Epsilon: 1.0),
            (Name: "negative-source-dest-near-f64-max", SourceX: -double.MaxValue * 0.75, SourceY: double.MaxValue * 0.75, SourceScale: Math.ScaleB(1.0,970), DestinationX: -double.MaxValue * 0.75, DestinationY: double.MaxValue * 0.75, DestinationScale: Math.ScaleB(1.0,970), Epsilon: 1.0),
            (Name: "source-dest-f64-max", SourceX: double.MaxValue, SourceY: -double.MaxValue, SourceScale: Math.ScaleB(1.0,971), DestinationX: double.MaxValue, DestinationY: -double.MaxValue, DestinationScale: Math.ScaleB(1.0,971), Epsilon: 1.0),
            (Name: "negative-source-dest-f64-max", SourceX: -double.MaxValue, SourceY: double.MaxValue, SourceScale: Math.ScaleB(1.0,971), DestinationX: -double.MaxValue, DestinationY: double.MaxValue, DestinationScale: Math.ScaleB(1.0,971), Epsilon: 1.0),
        };
        var horizonLines = new List<string>(120);
        foreach (var item in scenarios)
        {
            var source = new[]
            {
                new PointF64(item.SourceX,item.SourceY),
                new PointF64(item.SourceX+item.SourceScale,item.SourceY),
                new PointF64(item.SourceX+item.SourceScale,item.SourceY+item.SourceScale),
                new PointF64(item.SourceX,item.SourceY+item.SourceScale),
            };
            var destination = new[]
            {
                new PointF64(item.DestinationX,item.DestinationY),
                new PointF64(item.DestinationX+item.DestinationScale*4.0/3.0,item.DestinationY),
                new PointF64(item.DestinationX+item.DestinationScale*4.0/3.0,item.DestinationY+item.DestinationScale*4.0/3.0),
                new PointF64(item.DestinationX,item.DestinationY+item.DestinationScale),
            };
            var transform=PerspectiveTransform.FromPointF64(source,destination);
            foreach (var (edge,delta) in new[] { ("before",-item.Epsilon),("at",0.0),("after",item.Epsilon) })
            {
                var point=new PointF64(item.SourceX+(4.0+delta)*item.SourceScale,item.SourceY+0.25*item.SourceScale);
                var forward=transform.Transform(point);
                var inverse=transform.TransformInverse(forward);
                horizonLines.Add($"translated-horizon={item.Name}|{edge}|coeffs={transform.PrintCoeffs()}|point={PointBits(point)}|forward={PointBits(forward)}|inverse={PointBits(inverse)}");
            }
        }
        var horizonActual=string.Join('\n',horizonLines)+"\n";
#if DEBUG
        const string horizonFixtureName="perspective-translated-horizons-debug.snap";
#else
        const string horizonFixtureName="perspective-translated-horizons-release.snap";
#endif
        var horizonFixture=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","Transforms",horizonFixtureName)).Replace("\r\n","\n");
        Assert.Equal(horizonFixture,horizonActual);
    }

    [Fact]
    public void Polar_conversion_uses_radians_and_preserves_radius()
    {
        var p = new PointF64(3,4);
        var polar=PolarF64.FromPoint(p);
        Assert.Equal(5,polar.R,12);
        var back=polar.ToPoint();
        Assert.Equal(p.X,back.X,12);
        Assert.Equal(p.Y,back.Y,12);
    }
}
