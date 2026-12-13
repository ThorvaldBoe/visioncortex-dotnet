namespace VisionCortex;

/// <summary>Binary medial-axis image with run-width sample statistics.</summary>
public sealed record Skeleton(BinaryImage Image, SampleStat Stat);

public sealed partial class BinaryImage
{
    /// <summary>Computes the four-direction scanline medial-axis approximation used by VisionCortex 0.9.3.</summary>
    public Skeleton ToSkeleton()
    {
        if (Width > ushort.MaxValue || Height > ushort.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(Width), $"image too large: width={Width}, height={Height}");

        var boundary = Shape.ImageBoundary(this);
        var centerX = new bool[checked(Width * Height)];
        var centerY = new bool[centerX.Length];
        var centerXY = new bool[centerX.Length];
        var centerYX = new bool[centerX.Length];
        var spanX = new ushort[centerX.Length];
        var spanY = new ushort[centerX.Length];
        var spanXY = new ushort[centerX.Length];
        var spanYX = new ushort[centerX.Length];
        var result = new BinaryImage(Width, Height);
        int Idx(int x, int y) => y * Width + x;

        // Horizontal runs.
        for (var y = 0; y < Height; y++)
        {
            var u = false; var span = 0;
            for (var x = 0; x <= Width; x++)
            {
                var newSpan = false;
                if (x < Width)
                {
                    var v = GetPixel(x, y);
                    if (!u && v) span = 0;
                    else if (u && !v) newSpan = true;
                    if (v) span++;
                    u = v;
                }
                else if (u) newSpan = true;
                if (!newSpan) continue;
                for (var b = x - span; b < x; b++)
                {
                    if (b == x - span / 2 - 1) centerX[Idx(b, y)] = true;
                    spanX[Idx(b, y)] = checked((ushort)span);
                }
            }
        }

        // Vertical runs.
        for (var x = 0; x < Width; x++)
        {
            var u = false; var span = 0;
            for (var y = 0; y <= Height; y++)
            {
                var newSpan = false;
                if (y < Height)
                {
                    var v = GetPixel(x, y);
                    if (!u && v) span = 0;
                    else if (u && !v) newSpan = true;
                    if (v) span++;
                    u = v;
                }
                else if (u) newSpan = true;
                if (!newSpan) continue;
                for (var b = y - span; b < y; b++)
                {
                    if (b == y - span / 2 - 1) centerY[Idx(x, b)] = true;
                    spanY[Idx(x, b)] = checked((ushort)span);
                }
            }
        }

        // North-east diagonal lines, starting along the top and right edges.
        var x0 = 0; var y0 = 0; var xx = 0; var yy = 0;
        while (x0 < Width && y0 < Height)
        {
            var u = false; var span = 0;
            while (x0 <= Width && y0 >= -1)
            {
                var newSpan = false;
                if (x0 < Width && y0 >= 0)
                {
                    var v = GetPixel(x0, y0);
                    if (!u && v) span = 0;
                    else if (u && !v) newSpan = true;
                    if (v) span++;
                    u = v;
                }
                else if (u) newSpan = true;
                if (newSpan)
                {
                    var bx = x0 - span; var by = y0 + span;
                    while (bx < x0 && by > y0)
                    {
                        if (bx == x0 - span / 2 - 1) centerXY[Idx(bx, by)] = true;
                        spanXY[Idx(bx, by)] = checked((ushort)span);
                        bx++; by--;
                    }
                }
                x0++; y0--;
            }
            if (yy < Height - 1) yy++;
            else xx++;
            x0 = xx; y0 = yy;
        }

        // South-east diagonal lines, starting along the top and left edges.
        // The Rust baseline evaluates usize width - 1 here even for an empty
        // image: Debug panics at width zero, while Release wraps to usize::MAX.
        x0 = 0; y0 = 0; xx = unchecked((int)RustArithmetic.SubtractNUInt((nuint)Width, 1)); yy = 0;
        while (x0 < Width && y0 < Height)
        {
            var u = false; var span = 0;
            while (x0 <= Width && y0 <= Height)
            {
                var newSpan = false;
                if (x0 < Width && y0 < Height)
                {
                    var v = GetPixel(x0, y0);
                    if (!u && v) span = 0;
                    else if (u && !v) newSpan = true;
                    if (v) span++;
                    u = v;
                }
                else if (u) newSpan = true;
                if (newSpan)
                {
                    var bx = x0 - span; var by = y0 - span;
                    while (bx < x0 && by < y0)
                    {
                        if (bx == x0 - span / 2 - 1) centerYX[Idx(bx, by)] = true;
                        spanYX[Idx(bx, by)] = checked((ushort)span);
                        bx++; by++;
                    }
                }
                x0++; y0++;
            }
            if (xx > 0) xx--;
            else yy++;
            x0 = xx; y0 = yy;
        }

        // Keep a center candidate only when it has the smallest span under the upstream tie rules.
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            var i = Idx(x, y);
            var u = centerX[i]; var v = centerY[i]; var w = centerXY[i]; var z = centerYX[i];
            if (!(u || v || w || z)) continue;
            var sx = spanX[i]; var sy = spanY[i]; var sxy = spanXY[i]; var syx = spanYX[i];
            var on = u && sx <= sy && sx <= sxy && sx <= syx
                || v && sy < sx && sy <= sxy && sy <= syx
                || w && sxy < sx && sxy < sy && sxy <= syx
                || z && syx < sx && syx < sy && syx < sxy;
            var min = Math.Min(Math.Min(sx, sy), Math.Min(sxy, syx));
            if (on && boundary.GetPixel(x, y) && min > 1) on = false;
            if (on) result.SetPixel(x, y, true);
        }

        var stat = new SampleStatBuilder();
        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            if (!result.GetPixel(x, y)) continue;
            var connected = result.GetPixelSafe(x - 1, y) || result.GetPixelSafe(x + 1, y) ||
                result.GetPixelSafe(x, y - 1) || result.GetPixelSafe(x, y + 1) ||
                result.GetPixelSafe(x - 1, y - 1) || result.GetPixelSafe(x - 1, y + 1) ||
                result.GetPixelSafe(x + 1, y - 1) || result.GetPixelSafe(x + 1, y + 1);
            if (!connected) { result.SetPixel(x, y, false); continue; }
            var i = Idx(x, y);
            var sx = spanX[i]; var sy = spanY[i]; var sxy = spanXY[i]; var syx = spanYX[i];
            var diameter = 0;
            if (centerX[i] && sx <= sy && sx <= sxy && sx <= syx) diameter = sx;
            if (centerY[i] && sy < sx && sy <= sxy && sy <= syx) diameter = sy;
            if (centerXY[i] && sxy < sx && sxy < sy && sxy <= syx) diameter = sxy;
            if (centerYX[i] && syx < sx && syx < sy && syx < sxy) diameter = syx;
            if (diameter > 0) stat.Add(diameter);
        }
        return new Skeleton(result, stat.Build());
    }
}

public sealed partial class Shape
{
    public Skeleton ToSkeleton() => Image.ToSkeleton();
}
