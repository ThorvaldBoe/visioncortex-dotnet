namespace VisionCortex;

/// <summary>Integer point corresponding to VisionCortex <c>PointI32</c>.</summary>
public readonly record struct PointI32(int X, int Y)
{
    public static PointI32 New(int x, int y) => new(x, y);
}

/// <summary>Double precision point corresponding to VisionCortex <c>PointF64</c>.</summary>
public readonly record struct PointF64(double X, double Y)
{
    public static PointF64 New(double x, double y) => new(x, y);
    public static PointF64 operator +(PointF64 a, PointF64 b) => new(a.X+b.X,a.Y+b.Y);
    public static PointF64 operator -(PointF64 a, PointF64 b) => new(a.X-b.X,a.Y-b.Y);
    public static PointF64 operator -(PointF64 p) => new(-p.X,-p.Y);
    public static PointF64 operator *(PointF64 p,double scale) => new(p.X*scale,p.Y*scale);
    public static PointF64 operator *(double scale,PointF64 p) => p*scale;
    public static PointF64 operator /(PointF64 p,double scale) => new(p.X/scale,p.Y/scale);
    public double Dot(PointF64 other) => X*other.X+Y*other.Y;
    public double Length => Math.Sqrt(Dot(this));
    public PointF64 Translate(PointF64 vector) => this + vector;
    public PointF64 Rotate(PointF64 origin, double angle)
    {
        var c = Math.Cos(angle); var s = Math.Sin(angle);
        var x = X - origin.X; var y = Y - origin.Y;
        return new(c * x - s * y + origin.X, s * x + c * y + origin.Y);
    }
}

/// <summary>Single precision point used by color image interpolation.</summary>
public readonly record struct PointF32(float X, float Y);
