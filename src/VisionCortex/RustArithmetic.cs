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

    public static int DivideI32(int left, int right)
    {
        if (right == 0) throw new DivideByZeroException();
        if (left == int.MinValue && right == -1)
            throw new OverflowException();
        return left / right;
    }

    public static int NegateI32(int value)
    {
#if DEBUG
        return checked(-value);
#else
        return unchecked(-value);
#endif
    }

    public static int AbsI32(int value)
    {
#if DEBUG
        return Math.Abs(value);
#else
        return value == int.MinValue ? int.MinValue : Math.Abs(value);
#endif
    }

    public static byte AddU8(byte left, byte right)
    {
#if DEBUG
        return checked((byte)(left + right));
#else
        return unchecked((byte)(left + right));
#endif
    }

    public static byte SubtractU8(byte left, byte right)
    {
#if DEBUG
        return checked((byte)(left - right));
#else
        return unchecked((byte)(left - right));
#endif
    }

    public static byte MultiplyU8(byte left, byte right)
    {
#if DEBUG
        return checked((byte)(left * right));
#else
        return unchecked((byte)(left * right));
#endif
    }

    public static nuint AddNUInt(nuint left, nuint right)
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }

    public static nuint SubtractNUInt(nuint left, nuint right)
    {
#if DEBUG
        return checked(left - right);
#else
        return unchecked(left - right);
#endif
    }

    public static nuint MultiplyNUInt(nuint left, nuint right)
    {
#if DEBUG
        return checked(left * right);
#else
        return unchecked(left * right);
#endif
    }

    public static nuint OneShiftLeftNUInt(nuint shift)
    {
        var width = IntPtr.Size * 8;
#if DEBUG
        if (shift >= (nuint)width) throw new OverflowException("Shift count is outside the native integer width.");
#endif
        return (nuint)1 << ((int)shift & (width - 1));
    }

    public static uint AddU32(uint left, uint right)
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }

    public static uint SubtractU32(uint left, uint right)
    {
#if DEBUG
        return checked(left - right);
#else
        return unchecked(left - right);
#endif
    }

    public static ulong AddU64(ulong left, ulong right)
    {
#if DEBUG
        return checked(left + right);
#else
        return unchecked(left + right);
#endif
    }
}
