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
}
