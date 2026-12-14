using System.Runtime.InteropServices;

namespace VisionCortex;

/// <summary>A row-major vector with VisionCortex's two-dimensional indexing helpers.</summary>
public sealed class Field<T>
{
    private readonly List<T> _data;
    private readonly nuint _width;
    private readonly nuint _height;

    private Field(nuint width, nuint height, List<T> data)
    {
        _width = width;
        _height = height;
        _data = data;
    }

    public int Width => checked((int)_width);
    public int Height => checked((int)_height);
    public nuint WidthUSize => _width;
    public nuint HeightUSize => _height;
    public IReadOnlyList<T> Data => _data;

    public static Field<T>? WithVector(int width, int height, IEnumerable<T> data)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        return WithVector((nuint)width, (nuint)height, data);
    }

    /// <summary>Constructs a field with Rust-native pointer-sized dimensions.</summary>
    public static Field<T>? WithVector(nuint width, nuint height, IEnumerable<T> data)
    {
        var values = data.ToList();
        var expectedCount = RustArithmetic.MultiplyNUInt(width, height);
        return (nuint)values.Count == expectedCount ? new(width, height, values) : null;
    }

    public static Field<TValue> WithDefault<TValue>(int width, int height) where TValue : new()
    {
        ValidateDimensions(width, height);
        return new((nuint)width, (nuint)height, Enumerable.Range(0, checked(width * height)).Select(_ => new TValue()).ToList());
    }

    public static Field<TValue> WithDefault<TValue>(nuint width, nuint height) where TValue : new()
    {
        var count = NativeElementCount(width, height);
        return new(width, height, Enumerable.Range(0, count).Select(_ => new TValue()).ToList());
    }

    public static Field<T> WithInitial(int width, int height, T value)
    {
        ValidateDimensions(width, height);
        return new((nuint)width, (nuint)height, Enumerable.Repeat(value, checked(width * height)).ToList());
    }

    public static Field<T> WithInitial(nuint width, nuint height, T value)
    {
        var count = NativeElementCount(width, height);
        return new(width, height, Enumerable.Repeat(value, count).ToList());
    }

    public T? Peek(int index) => (uint)index < (uint)_data.Count ? _data[index] : default;
    public T? Peek(nuint index) => index < (nuint)_data.Count ? _data[(int)index] : default;
    public bool TryPeek(int index, out T value)
    {
        if ((uint)index < (uint)_data.Count) { value = _data[index]; return true; }
        value = default!;
        return false;
    }
    public bool TryPeek(nuint index, out T value)
    {
        if (index < (nuint)_data.Count) { value = _data[(int)index]; return true; }
        value = default!;
        return false;
    }
    public T? Replace(int index, T value)
    {
        if ((uint)index >= (uint)_data.Count) return default;
        var old = _data[index]; _data[index] = value; return old;
    }
    public T? Replace(nuint index, T value)
    {
        if (index >= (nuint)_data.Count) return default;
        var intIndex = (int)index;
        var old = _data[intIndex]; _data[intIndex] = value; return old;
    }
    public T Get(int index) => _data[index];
    public void Set(int index, T value) { if ((uint)index < (uint)_data.Count) _data[index] = value; }
    public void Set(nuint index, T value) { if (index < (nuint)_data.Count) _data[(int)index] = value; }
    public (int X, int Y) Locate(int index) => (index % Width, index / Width);
    public (nuint X, nuint Y) Locate(nuint index) => (index % _width, index / _width);
    public int IndexAt(int x, int y) => checked(Width * y + x);
    public nuint IndexAt(nuint x, nuint y) => RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt(_width, y), x);
    public IEnumerator<T> GetEnumerator() => _data.GetEnumerator();

    /// <summary>Returns a mutable row-major view, corresponding to Rust's <c>iter_mut</c>.</summary>
    public Span<T> AsSpan() => CollectionsMarshal.AsSpan(_data);

    /// <summary>Returns a read-only row-major view over the field values.</summary>
    public ReadOnlySpan<T> AsReadOnlySpan() => CollectionsMarshal.AsSpan(_data);

    /// <summary>Updates one element when its linear index is in range.</summary>
    public bool TryUpdate(int index, Func<T, T> update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if ((uint)index >= (uint)_data.Count) return false;
        _data[index] = update(_data[index]);
        return true;
    }
    public bool TryUpdate(nuint index, Func<T, T> update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (index >= (nuint)_data.Count) return false;
        var intIndex = (int)index;
        _data[intIndex] = update(_data[intIndex]);
        return true;
    }

    private static void ValidateDimensions(int width, int height)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        _ = checked(width * height);
    }

    private static int NativeElementCount(nuint width, nuint height)
    {
        var count = RustArithmetic.MultiplyNUInt(width, height);
        return count > int.MaxValue ? throw new OverflowException("Field data exceeds the maximum .NET list length.") : (int)count;
    }
}
