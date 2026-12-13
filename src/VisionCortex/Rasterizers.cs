namespace VisionCortex;

public static class Rasterizers
{
    public static BresenhamIterator Bresenham(PointI32 start,PointI32 end)
    {
        var dx=RustArithmetic.SubtractI32(end.X,start.X);var dy=RustArithmetic.SubtractI32(end.Y,start.Y);
        var adx=RustArithmetic.AbsI32(dx);var ady=RustArithmetic.AbsI32(dy);
        var sx=dx>0?1:-1;var sy=dy>0?1:-1;var horizontal=adx>ady;
        return new(Enumerate(start,end,sx,sy,adx,ady,horizontal).GetEnumerator());
    }

    private static IEnumerable<PointI32> Enumerate(PointI32 start,PointI32 end,int sx,int sy,int adx,int ady,bool horizontal)
    {
        var x=start.X;var y=start.Y;var eps=0;
        if(horizontal)
        {
            while(sx<0?x>=end.X:x<=end.X){yield return new(x,y);eps=RustArithmetic.AddI32(eps,ady);if((eps<<1)>=adx){y=RustArithmetic.AddI32(y,sy);eps=RustArithmetic.SubtractI32(eps,adx);}x=RustArithmetic.AddI32(x,sx);}
        }
        else
        {
            while(sy<0?y>=end.Y:y<=end.Y){yield return new(x,y);eps=RustArithmetic.AddI32(eps,adx);if((eps<<1)>=ady){x=RustArithmetic.AddI32(x,sx);eps=RustArithmetic.SubtractI32(eps,ady);}y=RustArithmetic.AddI32(y,sy);}
        }
    }
    public static TriangleRasterizer WalkTriangle(PointI32 a,PointI32 b,PointI32 c) =>
        new(WalkTriangleSequence(a,b,c).GetEnumerator());

    private static IEnumerable<PointI32> WalkTriangleSequence(PointI32 a,PointI32 b,PointI32 c)
    {
        var points=Bresenham(b,c).Concat(Bresenham(a,c)).Concat(Bresenham(a,b))
            .OrderBy(p=>p.Y).ThenBy(p=>p.X).ToArray();
        for(var i=0;i<points.Length;)
        {
            var p=points[i];
            if(i+1<points.Length&&p.Y==points[i+1].Y)
            {
                for(var x=p.X;x<points[i+1].X;x++)yield return new(x,p.Y);
                i++;
            }
            else { yield return p; i++; }
        }
    }
    public static void RasterizeTriangle(PointI32 a,PointI32 b,PointI32 c,BinaryImage image)
    {
        foreach(var p in WalkTriangle(a,b,c))image.SetPixelSafe(p.X,p.Y,true);
    }
}

/// <summary>Single-pass line iterator corresponding to Rust's <c>BresenhamIterator</c>.</summary>
public sealed class BresenhamIterator : IEnumerator<PointI32>, IEnumerable<PointI32>
{
    private readonly IEnumerator<PointI32> _iterator;
    internal BresenhamIterator(IEnumerator<PointI32> iterator) => _iterator = iterator;
    public PointI32 Current => _iterator.Current;
    object System.Collections.IEnumerator.Current => Current;
    public PointI32? Next() => MoveNext() ? Current : null;
    public bool MoveNext() => _iterator.MoveNext();
    public void Reset() => throw new NotSupportedException("This is a single-pass iterator.");
    public void Dispose() => _iterator.Dispose();
    public IEnumerator<PointI32> GetEnumerator() => this;
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>Single-pass filled-triangle iterator corresponding to Rust's <c>TriangleRasterizer</c>.</summary>
public sealed class TriangleRasterizer : IEnumerator<PointI32>, IEnumerable<PointI32>
{
    private readonly IEnumerator<PointI32> _iterator;
    internal TriangleRasterizer(IEnumerator<PointI32> iterator) => _iterator = iterator;
    public PointI32 Current => _iterator.Current;
    object System.Collections.IEnumerator.Current => Current;
    public PointI32? Next() => MoveNext() ? Current : null;
    public bool MoveNext() => _iterator.MoveNext();
    public void Reset() => throw new NotSupportedException("This is a single-pass iterator.");
    public void Dispose() => _iterator.Dispose();
    public IEnumerator<PointI32> GetEnumerator() => this;
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
