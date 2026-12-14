namespace VisionCortex;

/// <summary>Ordered cubic Bezier chain using the pinned VisionCortex 0.9.3 spline semantics.</summary>
public sealed class Spline
{
    public List<PointF64> Points { get; }
    public Spline() : this([]) { }
    public Spline(IEnumerable<PointF64> points)=>Points=[..points];
    public Spline(PointF64 start)=>Points=[start];
    public int Length=>Points.Count;
    public nuint LengthUSize=>(nuint)Points.Count;
    public int NumCurves=>Points.Count==0?0:(Points.Count-1)/3;
    public nuint NumCurvesUSize=>(nuint)NumCurves;
    public bool IsEmpty=>Points.Count<=3;
    public void Add(PointF64 control1,PointF64 control2,PointF64 end){Points.Add(control1);Points.Add(control2);Points.Add(end);}
    public void Offset(PointF64 offset){for(var i=0;i<Points.Count;i++)Points[i]+=offset;}
    public IEnumerable<IReadOnlyList<PointF64>> GetControlPoints()
    {
        for(var i=0;i+3<Points.Count;i+=3)yield return Points.Skip(i).Take(4).ToArray();
    }
    public string ToSvgString(bool close,PointF64 offset=default,int? precision=null)
    {
        if(IsEmpty)return string.Empty;
        if((Points.Count-1)%3!=0)throw new InvalidOperationException("Invalid spline! Length must be 1+3n.");
        var s=$"M{NumberFormat.Format(Points[0].X+offset.X,precision)} {NumberFormat.Format(Points[0].Y+offset.Y,precision)} ";
        for(var i=1;i<Points.Count;i+=3)
            s+=$"C{NumberFormat.Format(Points[i].X+offset.X,precision)} {NumberFormat.Format(Points[i].Y+offset.Y,precision)} {NumberFormat.Format(Points[i+1].X+offset.X,precision)} {NumberFormat.Format(Points[i+1].Y+offset.Y,precision)} {NumberFormat.Format(Points[i+2].X+offset.X,precision)} {NumberFormat.Format(Points[i+2].Y+offset.Y,precision)} ";
        return close?s+"Z ":s;
    }
    public static Spline FromPathF64(PathF64 source,double spliceThreshold)
    {
        var splice=SubdivideSmooth.FindSplicePoints(source,spliceThreshold,true);
        if(source.Count==0)throw new InvalidOperationException("Closed spline input must contain a repeated endpoint.");
        var points=source.Path.Take(source.Count-1).ToList();var length=points.Count;
        if(length<=1)return new(new PointF64(0,0));
        if(length==2){var line=new Spline(points[0]);line.Add(points[1],points[1],points[1]);return line;}
        var cuts=splice.Select((cut,index)=>(cut,index)).Where(static x=>x.cut).Select(static x=>x.index).ToList();
        if(cuts.Count==0)cuts.Add(0);if(cuts.Count==1)cuts.Add((cuts[0]+length/2)%length);
        Spline? result=null;
        for(var i=0;i<cuts.Count;i++)
        {
            var from=cuts[i];var to=cuts[(i+1)%cuts.Count];var subpath=CircularSubpath(points,from,to);
            foreach(var curve in SubdivideSmooth.FitPointsWithBeziers(subpath,10.0))
            {
                result??=new Spline(curve[0]);result.Add(curve[1],curve[2],curve[3]);
            }
        }
        return result??new Spline(new PointF64(0,0));
    }
    public static Spline FromImage(BinaryImage image,bool clockwise,double cornerThreshold,double outsetRatio,double segmentLength,int maxIterations,double spliceThreshold)
    {
        var path=PathI32.ImageToPath(image,clockwise,PathSimplifyMode.Polygon).Smooth(cornerThreshold,outsetRatio,segmentLength,maxIterations);
        return FromPathF64(path,spliceThreshold);
    }
    public static Spline FromImage(BinaryImage image,bool clockwise,double cornerThreshold,double outsetRatio,double segmentLength,nuint maxIterations,double spliceThreshold)
    {
        var path=PathI32.ImageToPath(image,clockwise,PathSimplifyMode.Polygon).Smooth(cornerThreshold,outsetRatio,segmentLength,maxIterations);
        return FromPathF64(path,spliceThreshold);
    }
    private static List<PointF64> CircularSubpath(IReadOnlyList<PointF64> points,int from,int to)
    {
        if(from==to)return [];
        if(from<to)return points.Skip(from).Take(to-from+1).ToList();
        return points.Skip(from).Concat(points.Take(to+1)).ToList();
    }
}
