namespace VisionCortex;

public interface ITransform
{
    PointI32 Transform(PointI32 point);
    BoundingRect TransformRect(BoundingRect rect);
}

/// <summary>Integer affine scale and translation between two bounding rectangles.</summary>
public sealed class RectangularTransform : ITransform
{
    public BoundingRect A { get; }
    public BoundingRect B { get; }
    public RectangularTransform() : this(default, default) { }
    public RectangularTransform(BoundingRect a, BoundingRect b) { A = a; B = b; }
    public static RectangularTransform NewRectRect(BoundingRect a, BoundingRect b) => new(a,b);
    public static RectangularTransform NewPointPoint(PointI32 a, PointI32 b) => new(BoundingRect.NewXYWH(a.X,a.Y,1,1), BoundingRect.NewXYWH(b.X,b.Y,1,1));
    public static RectangularTransform NewPoint(PointI32 b) => new(BoundingRect.NewXYWH(0,0,1,1), BoundingRect.NewXYWH(b.X,b.Y,1,1));
    public PointI32 Transform(PointI32 point)
    {
        if (A.IsEmpty || B.IsEmpty) return point;
        var x = RustArithmetic.AddI32(
            RustArithmetic.DivideI32(RustArithmetic.MultiplyI32(RustArithmetic.SubtractI32(point.X, A.Left), B.Width), A.Width),
            B.Left);
        var y = RustArithmetic.AddI32(
            RustArithmetic.DivideI32(RustArithmetic.MultiplyI32(RustArithmetic.SubtractI32(point.Y, A.Top), B.Height), A.Height),
            B.Top);
        return new(x, y);
    }
    public BoundingRect TransformRect(BoundingRect rect)
    {
        var topLeft = Transform(new(rect.Left,rect.Top)); var bottomRight = Transform(new(rect.Right,rect.Bottom));
        return new(topLeft.X,topLeft.Y,bottomRight.X,bottomRight.Y);
    }
}

public readonly record struct PolarF64(double A, double R)
{
    public bool Equals(PolarF64 other) => A == other.A && R == other.R;
    public override int GetHashCode() => HashCode.Combine(A, R);
    public PointF64 ToPoint() => new(R*Math.Cos(A), R*Math.Sin(A));
    public static PolarF64 FromPoint(PointF64 point) => new(Math.Atan2(point.Y,point.X), Math.Sqrt(point.X*point.X+point.Y*point.Y));
}

public readonly record struct PolarF32(float A, float R)
{
    public bool Equals(PolarF32 other) => A == other.A && R == other.R;
    public override int GetHashCode() => HashCode.Combine(A, R);
    public PointF32 ToPoint() => new(R * MathF.Cos(A), R * MathF.Sin(A));
    public static PolarF32 FromPoint(PointF32 point) => new(MathF.Atan2(point.Y, point.X), point.Norm);
}

/// <summary>Runtime-sized matrix implementing the operations used by VisionCortex numeric transforms.</summary>
public sealed class Matrix
{
    public double[,] M { get; }
    public int Rows => M.GetLength(0);
    public int Columns => M.GetLength(1);
    public (nuint Rows,nuint Columns) DimensionsUSize => ((nuint)Rows,(nuint)Columns);
    public Matrix(int rows, int columns)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentOutOfRangeException.ThrowIfNegative(columns);
        M = new double[rows, columns];
    }
    public Matrix(double[,] values) => M = (double[,])values.Clone();
    public static Matrix Identity(int size)
    {
        var m = new double[size,size]; for (var i=0;i<size;i++) m[i,i]=1; return new(m);
    }
    public Matrix Transpose()
    {
        var result = new double[Columns,Rows];
        for(var i=0;i<Rows;i++) for(var j=0;j<Columns;j++) result[j,i]=M[i,j];
        return new(result);
    }
    public Matrix? Inverse()
    {
        if (Rows != Columns) throw new InvalidOperationException("Matrix must be square.");
        var n=Rows; var a=(double[,])M.Clone(); var inverse=Identity(n).M;
        for(var j=0;j<n;j++)
        {
            var pivot=0; var best=-1.0;
            for(var i=j;i<n;i++) { var v=Math.Abs(a[i,j]); if(v>best){pivot=i;best=v;} }
            SwapRows(a,pivot,j); SwapRows(inverse,pivot,j);
            var divisor=a[j,j]; if(divisor==0.0)return null;
            for(var k=j;k<n;k++)a[j,k]/=divisor;
            for(var k=n-1;k>=0;k--)inverse[j,k]/=divisor;
            for(var i=n-1;i>=0;i--) if(i!=j)
            {
                var factor=a[i,j];
                for(var k=j+1;k<n;k++)a[i,k]-=a[j,k]*factor;
                for(var k=n-1;k>=0;k--)inverse[i,k]-=inverse[j,k]*factor;
            }
        }
        return new(inverse);
    }
    public static Matrix Multiply(Matrix x, Matrix y)
    {
        if(x.Columns!=y.Rows)throw new ArgumentException("Matrix dimensions do not align.");
        var z=new double[x.Rows,y.Columns];
        for(var i=0;i<x.Rows;i++)for(var j=0;j<y.Columns;j++)
        {
            var sum=x.M[i,x.Columns-1]*y.M[x.Columns-1,j];
            for(var k=x.Columns-2;k>=1;)
            {
                var k0=k-1; sum+=x.M[i,k]*y.M[k,j]+x.M[i,k0]*y.M[k0,j]; k-=2;
            }
            if(x.Columns>1 && ((x.Columns-2)&1)==0)sum+=x.M[i,0]*y.M[0,j];
            z[i,j]=sum;
        }
        return new(z);
    }
    public double[] Multiply(IReadOnlyList<double> vector)
    {
        if(vector.Count!=Columns)throw new ArgumentException("Vector length does not match matrix width.");
        var result=new double[Rows];
        for(var i=0;i<Rows;i++)
        {
            var sum=M[i,Columns-1]*vector[Columns-1];
            for(var k=Columns-2;k>=1;){var k0=k-1;sum+=M[i,k]*vector[k]+M[i,k0]*vector[k0];k-=2;}
            if(Columns>1 && ((Columns-2)&1)==0)sum+=M[i,0]*vector[0];
            result[i]=sum;
        }
        return result;
    }
    public static double DotVV(IReadOnlyList<double> x, IReadOnlyList<double> y)
    {
        ArgumentNullException.ThrowIfNull(x);
        ArgumentNullException.ThrowIfNull(y);
        if (x.Count == 0 || x.Count != y.Count)
            throw new ArgumentException("Dot product vectors must have the same nonzero length.");
        var dot = x[^1] * y[^1];
        for (var i = x.Count - 2; i >= 1;)
        {
            var previous = i - 1;
            dot += x[i] * y[i] + x[previous] * y[previous];
            i -= 2;
        }
        if ((x.Count & 1) == 0) dot += x[0] * y[0];
        return dot;
    }
    public bool Equals(Matrix other,double epsilon)
    {
        if(Rows!=other.Rows||Columns!=other.Columns)return false;
        for(var i=0;i<Rows;i++)for(var j=0;j<Columns;j++)if(Math.Abs(M[i,j]-other.M[i,j])>epsilon)return false;
        return true;
    }
    public void Scale(double scalar){for(var i=0;i<Rows;i++)for(var j=0;j<Columns;j++)M[i,j]*=scalar;}
    public override string ToString()
    {
        var rows = new string[Rows];
        for (var i = 0; i < Rows; i++)
        {
            var values = new string[Columns];
            for (var j = 0; j < Columns; j++) values[j] = FormatDebug(M[i, j]);
            rows[i] = "    [" + string.Join(", ", values) + "],\n";
        }
        return "Matrix([\n" + string.Concat(rows) + "])";
    }
    private static void SwapRows(double[,] matrix,int a,int b){if(a==b)return;for(var j=0;j<matrix.GetLength(1);j++)(matrix[a,j],matrix[b,j])=(matrix[b,j],matrix[a,j]);}
    internal static string FormatDebug(double value)
    {
        if (double.IsNaN(value)) return "NaN";
        if (double.IsPositiveInfinity(value)) return "inf";
        if (double.IsNegativeInfinity(value)) return "-inf";
        var text = value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        text = PreferRustDecimalTie(text, value);
        if (value == 0) return text.Contains('-') ? "-0.0" : "0.0";
        if (Math.Abs(value) >= 1e16 || Math.Abs(value) < 1e-4)
        {
            if (!text.Contains('E') && !text.Contains('e')) text = ToRustScientific(text);
        }
        var exponentIndex = text.IndexOfAny(['E', 'e']);
        if (exponentIndex >= 0)
        {
            var mantissa = text[..exponentIndex];
            var exponent = int.Parse(text[(exponentIndex + 1)..], System.Globalization.CultureInfo.InvariantCulture);
            return mantissa + "e" + exponent.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        return text.Contains('.') ? text : text + ".0";
    }
    private static string ToRustScientific(string text)
    {
        var sign = text.Length > 0 && text[0] == '-' ? "-" : "";
        var unsigned = sign.Length == 0 ? text : text[1..];
        var decimalIndex = unsigned.IndexOf('.');
        var integerDigits = decimalIndex < 0 ? unsigned.Length : decimalIndex;
        var digits = unsigned.Replace(".", "", StringComparison.Ordinal);
        var firstNonZero = 0;
        while (firstNonZero < digits.Length && digits[firstNonZero] == '0') firstNonZero++;
        if (firstNonZero == digits.Length) return sign + "0.0";
        var exponent = integerDigits - firstNonZero - 1;
        var significand = digits[firstNonZero..].TrimEnd('0');
        var mantissa = significand.Length == 1 ? significand : significand[..1] + "." + significand[1..];
        return sign + mantissa + "e" + exponent.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    private static string PreferRustDecimalTie(string text, double value)
    {
        var exponentIndex = text.IndexOfAny(['E', 'e']);
        var mantissaEnd = exponentIndex < 0 ? text.Length : exponentIndex;
        var digitIndex = mantissaEnd - 1;
        while (digitIndex >= 0 && !char.IsAsciiDigit(text[digitIndex])) digitIndex--;
        if (digitIndex < 0) return text;

        var digit = text[digitIndex] - '0';
        if (digit == 9) return text;
        var adjacent = text[..digitIndex] + (char)('0' + digit + 1) + text[(digitIndex + 1)..];
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        const System.Globalization.NumberStyles style = System.Globalization.NumberStyles.Float;
        var exactText = ExactDecimalText(value);
        if (!decimal.TryParse(exactText, style, culture, out var exact)
            || !decimal.TryParse(text, style, culture, out var current)
            || !decimal.TryParse(adjacent, style, culture, out var candidate)) return text;
        return decimal.Abs(exact - current) == decimal.Abs(exact - candidate)
            && decimal.Abs(candidate) > decimal.Abs(current) ? adjacent : text;
    }
    private static string ExactDecimalText(double value)
    {
        var bits = unchecked((ulong)BitConverter.DoubleToInt64Bits(value));
        var exponentBits = (int)((bits >> 52) & 0x7ff);
        var significand = bits & 0x000f_ffff_ffff_ffff;
        var exponent = exponentBits == 0 ? -1074 : exponentBits - 1023 - 52;
        if (exponentBits != 0) significand |= 1UL << 52;
        if (significand == 0) return "0";

        var digits = new System.Numerics.BigInteger(significand);
        var decimalPlaces = 0;
        if (exponent >= 0) digits <<= exponent;
        else
        {
            decimalPlaces = -exponent;
            digits *= System.Numerics.BigInteger.Pow(new System.Numerics.BigInteger(5), decimalPlaces);
        }
        var text = digits.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (decimalPlaces > 0)
        {
            if (text.Length <= decimalPlaces) text = new string('0', decimalPlaces - text.Length + 1) + text;
            text = text.Insert(text.Length - decimalPlaces, ".");
            text = text.TrimEnd('0').TrimEnd('.');
        }
        return (bits >> 63) != 0 ? "-" + text : text;
    }
}

/// <summary>Four-point projective transform ported from the 0.9.3 least-squares construction.</summary>
public sealed class PerspectiveTransform
{
    private readonly double[] _coeffs; private readonly double[] _inverse;
    public PerspectiveTransform() { _coeffs=new double[8]; _inverse=new double[8]; }
    public PerspectiveTransform(double[] source,double[] destination)
    {
        if(source.Length!=8||destination.Length!=8)throw new ArgumentException("Exactly four x/y points are required.");
        _coeffs=Coefficients(source,destination); _inverse=Coefficients(destination,source);
    }
    public static PerspectiveTransform FromPointF64(IReadOnlyList<PointF64> source,IReadOnlyList<PointF64> destination)
    {
        if(source.Count!=4||destination.Count!=4)throw new ArgumentException("Exactly four points are required.");
        return new(source.SelectMany(p=>new[]{p.X,p.Y}).ToArray(),destination.SelectMany(p=>new[]{p.X,p.Y}).ToArray());
    }
    public PointF64 Transform(PointF64 p)=>Apply(_coeffs,p);
    public PointF64 TransformInverse(PointF64 p)=>Apply(_inverse,p);
    public string PrintCoeffs()=>"["+string.Join(", ",_coeffs.Select(Matrix.FormatDebug))+"]";
    private static PointF64 Apply(double[] c,PointF64 p)
    {
        var den=c[6]*p.X+c[7]*p.Y+1;
        return new((c[0]*p.X+c[1]*p.Y+c[2])/den,(c[3]*p.X+c[4]*p.Y+c[5])/den);
    }
    private static double[] Coefficients(double[] src,double[] dst)
    {
        var a=new double[8,8];
        for(var i=0;i<4;i++)
        {
            var x=src[i*2];var y=src[i*2+1];
            a[i*2,0]=x;a[i*2,1]=y;a[i*2,2]=1;a[i*2,6]=-dst[i*2]*x;a[i*2,7]=-dst[i*2]*y;
            a[i*2+1,3]=x;a[i*2+1,4]=y;a[i*2+1,5]=1;a[i*2+1,6]=-dst[i*2+1]*x;a[i*2+1,7]=-dst[i*2+1]*y;
        }
        var matA=new Matrix(a);var transpose=matA.Transpose();var inverse=Matrix.Multiply(transpose,matA).Inverse();
        if(inverse is null)return [1,0,0,0,1,0,0,0];
        var pseudo=Matrix.Multiply(inverse,transpose);var values=pseudo.Multiply(dst);
        for(var i=0;i<values.Length;i++)values[i]=Math.Round(values[i]*1e10,MidpointRounding.AwayFromZero)/1e10;
        return values;
    }
}
