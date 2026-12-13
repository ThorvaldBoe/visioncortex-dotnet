using System.Runtime.InteropServices;

namespace VisionCortex;

/// <summary>A row-major vector with VisionCortex's two-dimensional indexing helpers.</summary>
public sealed class Field<T>
{
    private readonly List<T> _data;

    private Field(int width, int height, List<T> data)
    {
        Width = width;
        Height = height;
        _data = data;
    }

    public int Width { get; }
    public int Height { get; }
    public IReadOnlyList<T> Data => _data;

    public static Field<T>? WithVector(int width, int height, IEnumerable<T> data)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        var values = data.ToList();
        var expectedCount = (long)width * height;
        return values.Count == expectedCount ? new(width, height, values) : null;
    }

    public static Field<TValue> WithDefault<TValue>(int width, int height) where TValue : new()
    {
        ValidateDimensions(width, height);
        return new(width, height, Enumerable.Range(0, checked(width * height)).Select(_ => new TValue()).ToList());
    }

    public static Field<T> WithInitial(int width, int height, T value)
    {
        ValidateDimensions(width, height);
        return new(width, height, Enumerable.Repeat(value, checked(width * height)).ToList());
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
    public (nuint X, nuint Y) Locate(nuint index) => (index % (nuint)Width, index / (nuint)Width);
    public int IndexAt(int x, int y) => checked(Width * y + x);
    public nuint IndexAt(nuint x, nuint y) => RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt((nuint)Width, y), x);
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
}
