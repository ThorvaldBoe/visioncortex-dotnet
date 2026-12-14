using FloCurves;
using FloCurves.V0_8_1.Bezier;

namespace VisionCortex;

/// <summary>VisionCortex 0.9.3 corner detection, path subdivision and curve-fit preparation.</summary>
public static class SubdivideSmooth
{
    public static List<bool> FindCorners(PathI32 path,double threshold,bool closed)
    {
        if(closed&&path.Path.Count==0)throw new InvalidOperationException("Closed path must include a repeated endpoint.");
        List<PointI32> points=closed?path.Path.Take(path.Path.Count-1).ToList():[..path.Path];var result=Enumerable.Repeat(false,points.Count).ToList();
        for(var i=0;i<points.Count;i++)
        {
            if(!closed&&(i==0||i==points.Count-1)){result[i]=true;continue;}
            var prev=i==0?points.Count-1:i-1;var next=(i+1)%points.Count;
            var a=Angle(Normalize(points[i]-points[prev]));var b=Angle(Normalize(points[next]-points[i]));
            if(Math.Abs(SignedAngleDifference(a,b))>=threshold)result[i]=true;
        }
        return result;
    }
    public static List<bool> FindCorners(PathF64 path,double threshold,bool closed)=>FindCorners(path.Path,threshold,closed);
    private static List<bool> FindCorners(IReadOnlyList<PointF64> original,double threshold,bool closed)
    {
        var path=DropClosure(original,closed);var result=Enumerable.Repeat(false,path.Count).ToList();
        for(var i=0;i<path.Count;i++)
        {
            if(!closed&&(i==0||i==path.Count-1)){result[i]=true;continue;}
            var prev=i==0?path.Count-1:i-1;var next=(i+1)%path.Count;
            var a=Angle(Normalize(path[i]-path[prev]));var b=Angle(Normalize(path[next]-path[i]));
            if(Math.Abs(SignedAngleDifference(a,b))>=threshold)result[i]=true;
        }
        return result;
    }
    public static List<bool> FindSplicePoints(PathF64 path,double threshold,bool closed)
    {
        var points=DropClosure(path.Path,closed);var result=Enumerable.Repeat(false,points.Count).ToList();
        var increasing=false;var started=false;var displacement=0.0;
        for(var i=0;i<points.Count;i++)
        {
            if(!closed&&(i==0||i==points.Count-1)){result[i]=true;displacement=0;continue;}
            var prev=i==0?points.Count-1:i-1;var next=(i+1)%points.Count;
            var a=Angle(Normalize(points[i]-points[prev]));var b=Angle(Normalize(points[next]-points[i]));
            var delta=SignedAngleDifference(a,b);var current=IsSignPositive(delta);
            if(!started){increasing=current;started=true;}else if(increasing!=current){result[i]=true;increasing=current;}
            displacement+=delta;if(Math.Abs(displacement)>=threshold)result[i]=true;if(result[i])displacement=0;
        }
        return result;
    }
    public static PointF64[][] FitPointsWithBeziers(IReadOnlyList<PointF64> points,double maxError)
    {
        if(points.Count==0)throw new InvalidOperationException("Cannot fit an empty point list.");
        var start=points[0];var end=points[^1];var dense=Densify(points,maxError);var curves=FitCurves(dense,maxError);
        if(curves.Count==0)return [[start,start,end,end]];
        var raw=curves;raw[0][0]=start;raw[^1][3]=end;
        for(var i=1;i<raw.Count;i++){var shared=Midpoint(raw[i-1][3],raw[i][0]);raw[i-1][3]=shared;raw[i][0]=shared;}
        return raw.Select(c=>RetractHandles(c[0],c[1],c[2],c[3])).ToArray();
    }
    public static PointF64[] FitPointsWithBezier(IReadOnlyList<PointF64> points,double maxError)
    {
        var curves=FitCurves(points,maxError);
        if(curves.Count==0)return [default,default,default,default];
        var c=curves[0];return RetractHandles(points[0],c[1],c[2],points[^1]);
    }
    private static List<PointF64[]> FitCurves(IReadOnlyList<PointF64> points,double maxError)
    {
        var coordinates=points.Select(static p=>new Coord2(p.X,p.Y)).ToArray();
        var curves=CurveFitting.FitCurve(coordinates,maxError);
        return curves?.Select(static curve=>new[]
        {
            new PointF64(curve.StartPoint.X,curve.StartPoint.Y),
            new PointF64(curve.ControlPoints.Control1.X,curve.ControlPoints.Control1.Y),
            new PointF64(curve.ControlPoints.Control2.X,curve.ControlPoints.Control2.Y),
            new PointF64(curve.EndPoint.X,curve.EndPoint.Y),
        }).ToList() ?? [];
    }
    public static (PathF64 Path,List<bool> Corners,bool Done) SubdivideKeepCorners(PathF64 input,IReadOnlyList<bool> corners,double outsetRatio,double segmentLength,bool closed)
    {
        var path=DropClosure(input.Path,closed);var output=new List<PointF64>();var newCorners=new List<bool>();var canTerminate=true;
        for(var i=0;i<path.Count;i++)
        {
            output.Add(path[i]);newCorners.Add(corners[i]);
            if(!closed&&i==path.Count-1)continue;
            var j=closed?(i+1)%path.Count:i+1;var length=Norm(path[i]-path[j]);if(length<=segmentLength)continue;
            var prev=closed?(i==0?path.Count-1:i-1):(i==0?i:i-1);
            var next=closed?(j+1)%path.Count:(j==path.Count-1?j:j+1);
            var prevLength=Norm(path[prev]-path[i]);var nextLength=Norm(path[next]-path[j]);
            if(prevLength/length>=2||nextLength/length>=2)continue;
            if(corners[i])prev=i;if(corners[j])next=j;if(prev==i&&next==j)continue;
            var p=FindNewPoint(path[i],path[j],path[prev],path[next],outsetRatio);output.Add(p);newCorners.Add(false);
            if(Norm(path[i]-p)>segmentLength||Norm(path[j]-p)>segmentLength)canTerminate=false;
        }
        if(closed)output.Add(output[0]);
        return (new PathF64(output),newCorners,canTerminate);
    }
    private static List<PointF64> Densify(IReadOnlyList<PointF64> points,double spacing)
    {
        var output=new List<PointF64>();
        for(var i=0;i+1<points.Count;i++)
        {
            var a=points[i];var b=points[i+1];output.Add(a);var distance=Norm(b-a);
            var n=spacing==0?(distance==0?0:int.MaxValue):(int)Math.Ceiling(distance/spacing);
            if(n==int.MaxValue)throw new InvalidOperationException("Zero spacing cannot densify a nonzero segment.");
            for(var k=1;k<n;k++){var t=(double)k/n;output.Add(new(a.X+(b.X-a.X)*t,a.Y+(b.Y-a.Y)*t));}
        }
        output.Add(points[^1]);return output;
    }
    private static PointF64 FindNewPoint(PointF64 pi,PointF64 pj,PointF64 p1,PointF64 p2,double outset)
    {
        var outer=Midpoint(pi,pj);var inner=Midpoint(p1,p2);var vector=outer-inner;var magnitude=vector.Length/outset;
        if(magnitude<Math.ScaleB(1.0,-52))return outer;return outer+Normalize(vector)*magnitude;
    }
    private static PointF64[] RetractHandles(PointF64 a,PointF64 b,PointF64 c,PointF64 d)
    {
        var da=a-d;var ab=b-a;var dab=SignedAngleDifference(Angle(Normalize(da)),Angle(Normalize(ab)));
        var bc=c-b;var abc=SignedAngleDifference(Angle(Normalize(ab)),Angle(Normalize(bc)));
        if(IsSignPositive(dab)!=IsSignPositive(abc)&&FindIntersection(a,b,c,d) is { } intersection)return [a,intersection,intersection,d];
        return [a,b,c,d];
    }
    private static PointF64? FindIntersection(PointF64 p1,PointF64 p2,PointF64 p3,PointF64 p4)
    {
        var denom=(p4.Y-p3.Y)*(p2.X-p1.X)-(p4.X-p3.X)*(p2.Y-p1.Y);
        var numera=(p4.X-p3.X)*(p1.Y-p3.Y)-(p4.Y-p3.Y)*(p1.X-p3.X);
        var numerb=(p2.X-p1.X)*(p1.Y-p3.Y)-(p2.Y-p1.Y)*(p1.X-p3.X);
        if(Negligible(denom)&&Negligible(numera)&&Negligible(numerb))return Midpoint(p1,p2);
        if(Negligible(denom))return null;var t=numera/denom;return new(p1.X+t*(p2.X-p1.X),p1.Y+t*(p2.Y-p1.Y));
    }
    private static List<PointF64> DropClosure(IReadOnlyList<PointF64> points,bool closed)
    {
        if(!closed)return [..points];if(points.Count==0)throw new InvalidOperationException("Closed path must include a repeated endpoint.");return points.Take(points.Count-1).ToList();
    }
    private static double Angle(PointF64 p)=>double.IsNegative(p.Y)?-Math.Acos(p.X):Math.Acos(p.X);
    private static PointF64 Normalize(PointF64 p)=>p/p.Length;
    private static PointF64 Normalize(PointI32 p)
    {
        var lengthSquared=RustArithmetic.AddI32(RustArithmetic.MultiplyI32(p.X,p.X),RustArithmetic.MultiplyI32(p.Y,p.Y));
        var length=Math.Sqrt(lengthSquared);
        return new((double)p.X/length,(double)p.Y/length);
    }
    private static double Norm(PointF64 p)=>p.Length;
    private static PointF64 Midpoint(PointF64 a,PointF64 b)=>(a+b)*.5;
    private static double SignedAngleDifference(double from,double to){if(from>to)to+=2*Math.PI;var d=to-from;return d>Math.PI?d-2*Math.PI:d;}
    private static bool IsSignPositive(double x)=>BitConverter.DoubleToInt64Bits(x)>=0;
    private static bool Negligible(double x)=>-1e-7<x&&x<1e-7;
}
