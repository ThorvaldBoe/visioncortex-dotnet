using System.Globalization;
using System.Numerics;

namespace VisionCortex;

/// <summary>Generic two-dimensional numeric point corresponding to Rust's <c>Point2&lt;T&gt;</c>.</summary>
public readonly record struct Point2<T>(T X, T Y) : IToSvgString, IAdditionOperators<Point2<T>, Point2<T>, Point2<T>> where T : INumber<T>
{
    // Rust derives PartialEq for each coordinate; IEEE floating types therefore
    // keep NaN unequal to itself instead of using Double.Equals semantics.
    public bool Equals(Point2<T> other) => X == other.X && Y == other.Y;
    public override int GetHashCode() => HashCode.Combine(X, Y);
    public static Point2<T> New(T x, T y) => new(x, y);
    public T Dot(Point2<T> other) => Add(Multiply(X, other.X), Multiply(Y, other.Y));
    public T LengthSquared => Dot(this);
    public Point2<T> Translate(Point2<T> vector) => this + vector;
    public bool IsZero => X == T.Zero && Y == T.Zero;

    public Point2<T> Rotate90Deg(Point2<T> origin, bool clockwise)
    {
        var x = Subtract(X, origin.X);
        var y = Subtract(Y, origin.Y);
        return clockwise ? new(Add(Negate(y), origin.X), Add(x, origin.Y)) : new(Add(y, origin.X), Add(Negate(x), origin.Y));
    }

    public string ToSvgString(int? precision = null)
    {
        string Format(T value)
        {
            if (typeof(T) == typeof(int)) return NumberFormat.Format(int.CreateChecked(value), precision);
            if (typeof(T) == typeof(double)) return NumberFormat.Format(double.CreateChecked(value), precision);
            return value.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty;
        }
        return $"{Format(X)},{Format(Y)}";
    }

    public static Point2<T> operator +(Point2<T> left, Point2<T> right) => new(Add(left.X, right.X), Add(left.Y, right.Y));
    public static Point2<T> operator -(Point2<T> left, Point2<T> right) => new(Subtract(left.X, right.X), Subtract(left.Y, right.Y));
    public static Point2<T> operator -(Point2<T> point) => new(Negate(point.X), Negate(point.Y));
    public static Point2<T> operator *(Point2<T> point, T scale) => new(Multiply(point.X, scale), Multiply(point.Y, scale));
    public static Point2<T> operator /(Point2<T> point, T scale) => new(Divide(point.X, scale), Divide(point.Y, scale));

    private static T Add(T left, T right)
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }

    private static T Subtract(T left, T right)
    {
#if DEBUG
        return checked(left - right);
#else
        return unchecked(left - right);
#endif
    }

    private static T Multiply(T left, T right)
    {
#if DEBUG
        return checked(left * right);
#else
        return unchecked(left * right);
#endif
    }

    private static T Negate(T value)
    {
#if DEBUG
        return checked(-value);
#else
        return unchecked(-value);
#endif
    }

    private static T Divide(T value, T divisor)
    {
#if DEBUG
        return checked(value / divisor);
#else
        return unchecked(value / divisor);
#endif
    }
}

/// <summary>Generic polar coordinate counterpart to Rust's <c>Polar2&lt;T&gt;</c>.</summary>
public readonly record struct Polar2<T>(T A, T R) where T : IFloatingPointIeee754<T>
{
    public bool Equals(Polar2<T> other) => A == other.A && R == other.R;
    public override int GetHashCode() => HashCode.Combine(A, R);
    public Point2<T> ToPoint() => new(R * T.Cos(A), R * T.Sin(A));
}

/// <summary>Floating-point operations on generic points.</summary>
public static class Point2FloatingExtensions
{
    public static T Norm<T>(this Point2<T> point) where T : IFloatingPointIeee754<T> => T.Sqrt(point.Dot(point));
    public static T DistanceTo<T>(this Point2<T> point, Point2<T> other) where T : IFloatingPointIeee754<T> => (point - other).Norm();

    public static Point2<T> Rotate<T>(this Point2<T> point, Point2<T> origin, T angle) where T : IFloatingPointIeee754<T>
    {
        var cosine = T.Cos(angle);
        var sine = T.Sin(angle);
        var x = point.X - origin.X;
        var y = point.Y - origin.Y;
        return new(cosine * x - sine * y + origin.X, sine * x + cosine * y + origin.Y);
    }

    public static Point2<T> RotateAboutOrigin<T>(this Point2<T> point, T angle) where T : IFloatingPointIeee754<T>
    {
        var cosine = T.Cos(angle);
        var sine = T.Sin(angle);
        return new(cosine * point.X - sine * point.Y, sine * point.X + cosine * point.Y);
    }

    public static Polar2<T> ToPolar<T>(this Point2<T> point) where T : IFloatingPointIeee754<T> =>
        new(T.Atan2(point.Y, point.X), point.Norm());

    public static Point2<T> GetNormalized<T>(this Point2<T> point) where T : IFloatingPointIeee754<T>
    {
        var norm = point.Norm();
        return norm == T.Zero ? default : point / norm;
    }

    public static Point2<T> Normalized<T>(this Point2<T> point) where T : IFloatingPointIeee754<T> => point.GetNormalized();
}
