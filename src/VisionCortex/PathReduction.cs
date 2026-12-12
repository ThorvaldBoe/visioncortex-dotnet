namespace VisionCortex;

public sealed partial class PathI32
{
    public PathI32? Reduce(double tolerance)
    {
        var result=PathReduction.Reduce(Path,tolerance);
        return result is null?null:new PathI32(result);
    }
}

public sealed partial class PathF64
{
    public PathF64? Reduce(double tolerance)
    {
        var result=PathReduction.Reduce(Path,tolerance);
        return result is null?null:new PathF64(result.Select(static p=>new PointF64(p.X,p.Y)));
    }
}

internal static class PathReduction
{
    private readonly record struct P(double X,double Y);
    public static List<PointI32>? Reduce(IReadOnlyList<PointI32> input,double tolerance)
    {
        var result=ReduceCore(input.Select(static p=>new P(p.X,p.Y)).ToList(),tolerance);
        return result?.Select(p=>new PointI32((int)p.X,(int)p.Y)).ToList();
    }
    public static List<PointF64>? Reduce(IReadOnlyList<PointF64> input,double tolerance)=>
        ReduceCore(input.Select(static p=>new P(p.X,p.Y)).ToList(),tolerance)?.Select(static p=>new PointF64(p.X,p.Y)).ToList();

    private static List<P>? ReduceCore(List<P> points,double tolerance)
    {
        if(points.Count==0)throw new InvalidOperationException("Cannot reduce an empty path.");
        if(points[0]!=points[^1])throw new InvalidOperationException("Closed path required.");
        var corners=new (int Index,P Point)[] { (0,points[0]),(0,points[0]),(0,points[0]),(0,points[0]) };
        for(var i=0;i<points.Count-1;i++)
        {
            var p=points[i];
            if(p.X<corners[0].Point.X)corners[0]=(i,p);
            if(p.Y<=corners[1].Point.Y)corners[1]=(i,p);
            if(p.X>=corners[2].Point.X)corners[2]=(i,p);
            if(p.Y>=corners[3].Point.Y)corners[3]=(i,p);
        }
        if(Math.Abs(corners[0].Point.X-corners[2].Point.X)<tolerance&&Math.Abs(corners[1].Point.Y-corners[3].Point.Y)<tolerance)return null;
        Array.Sort(corners,static (a,b)=>a.Index.CompareTo(b.Index));
        var last=new List<P>();for(var i=corners[3].Index;i<points.Count-1;i++)last.Add(points[i]);
        for(var i=0;i<=corners[0].Index;i++)last.Add(points[i]);
        var sections=new List<P>[]
        {
            points.GetRange(corners[0].Index,corners[1].Index-corners[0].Index+1),
            points.GetRange(corners[1].Index,corners[2].Index-corners[1].Index+1),
            points.GetRange(corners[2].Index,corners[3].Index-corners[2].Index+1),last,
        };
        var combined=new List<P>();
        for(var i=0;i<sections.Length;i++)
        {
            var reduced=ReduceOpen(sections[i],tolerance);
            if(i!=3&&reduced.Count>0)reduced.RemoveAt(reduced.Count-1);
            combined.AddRange(reduced);
        }
        return combined.Count<=3?null:combined;
    }
    private static List<P> ReduceOpen(List<P> original,double tolerance)
    {
        if(original.Count<=2||tolerance==0)return new(original);
        var sq=tolerance*tolerance;var radial=new List<P>{original[0]};var previous=original[0];
        foreach(var p in original.Skip(1))if(SqDistance(p,previous)>sq*.5){radial.Add(p);previous=p;}
        if(previous!=original[^1])radial.Add(original[^1]);
        var result=new List<P>{radial[0]};DouglasPeucker(radial,0,radial.Count-1,sq,result);result.Add(radial[^1]);return result;
    }
    private static void DouglasPeucker(List<P> p,int first,int last,double tolerance,List<P> output)
    {
        var max=tolerance;var index=0;
        for(var i=first+1;i<last;i++){var d=SqSegmentDistance(p[i],p[first],p[last]);if(d>max){index=i;max=d;}}
        if(max>tolerance){if(index-first>1)DouglasPeucker(p,first,index,tolerance,output);output.Add(p[index]);if(last-index>1)DouglasPeucker(p,index,last,tolerance,output);}
    }
    private static double SqDistance(P a,P b){var dx=a.X-b.X;var dy=a.Y-b.Y;return dx*dx+dy*dy;}
    private static double SqSegmentDistance(P p,P a,P b)
    {
        var x=a.X;var y=a.Y;var dx=b.X-x;var dy=b.Y-y;
        if(dx!=0||dy!=0){var t=((p.X-x)*dx+(p.Y-y)*dy)/(dx*dx+dy*dy);if(t>1){x=b.X;y=b.Y;}else if(t>0){x+=dx*t;y+=dy*t;}}
        dx=p.X-x;dy=p.Y-y;return dx*dx+dy*dy;
    }
}
