namespace VisionCortex;

/// <summary>Primitive signed-integer arithmetic with Rust debug/release overflow behavior.</summary>
internal static class RustArithmetic
{
    public static int AddI32(int left, int right)
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }

    public static int SubtractI32(int left, int right)
    {
#if DEBUG
        return checked(left - right);
#else
        return unchecked(left - right);
#endif
    }

    public static int MultiplyI32(int left, int right)
    {
#if DEBUG
        return checked(left * right);
#else
        return unchecked(left * right);
#endif
    }

    public static int NegateI32(int value)
    {
#if DEBUG
        return checked(-value);
#else
        return unchecked(-value);
#endif
    }
}
