namespace VisionCortex;

/// <summary>VisionCortex's flo_curves 0.3.1 cubic fitter, translated from the pinned dependency source.</summary>
internal static class FloCurves031
{
    private readonly record struct Curve(PointF64 Start,PointF64 C1,PointF64 C2,PointF64 End);
    private const int MaxIterations=4,MaxPointsToFit=100;
    private const double FitAttemptRatio=4.0;

    public static List<PointF64[]> Fit(IReadOnlyList<PointF64> points,double maxError)
    {
        if(points.Count<2)return [];
        var result=new List<PointF64[]>();var blocks=((points.Count-1)/MaxPointsToFit)+1;
        for(var block=0;block<blocks;block++)
        {
            var start=block*MaxPointsToFit;var count=Math.Min(MaxPointsToFit,points.Count-start);if(count<2)continue;
            var chunk=points.Skip(start).Take(count).ToList();
            result.AddRange(FitCubic(chunk,Unit(chunk[1]-chunk[0]),Unit(chunk[^2]-chunk[^1]),maxError));
        }
        return result;
    }
    private static List<PointF64[]> FitCubic(List<PointF64> points,PointF64 startTangent,PointF64 endTangent,double maxError)
    {
        if(points.Count<=2)
        {
            var direction=points[1]-points[0];return [[points[0],points[0]+direction*.33,points[0]+direction*.66,points[1]]];
        }
        var chords=ChordParameters(points);var curve=Generate(points,chords,startTangent,endTangent);
        var (error,split)=MaxError(points,chords,curve);
        if(error>maxError&&error<maxError*FitAttemptRatio)
        {
            for(var iteration=0;iteration<MaxIterations;iteration++)
            {
                chords=Reparameterize(points,chords,curve);curve=Generate(points,chords,startTangent,endTangent);
                (error,split)=MaxError(points,chords,curve);if(error<=maxError)break;
            }
        }
        if(error<=maxError)return [[curve.Start,curve.C1,curve.C2,curve.End]];
        // The pinned fitter chooses an interior maximum-error sample as the recursive split.
        split=Math.Clamp(split,1,points.Count-2);
        var center=Unit(((points[split-1]-points[split])+(points[split]-points[split+1]))*.5);
        var left=FitCubic(points.Take(split+1).ToList(),startTangent,center,maxError);
        var right=FitCubic(points.Skip(split).ToList(),center*-1.0,endTangent,maxError);
        left.AddRange(right);return left;
    }
    private static List<double> ChordParameters(IReadOnlyList<PointF64> p)
    {
        var values=new List<double>{0};var total=0.0;
        for(var i=1;i<p.Count;i++){total+=Distance(p[i-1],p[i]);values.Add(total);}
        for(var i=0;i<values.Count;i++)values[i]/=total;
        return values;
    }
    private static Curve Generate(IReadOnlyList<PointF64> p,IReadOnlyList<double> u,PointF64 tan1,PointF64 tan2)
    {
        var a=new (PointF64 A1,PointF64 A2)[u.Count];
        for(var i=0;i<u.Count;i++)
        {
            var t=u[i];var inv=1-t;var b1=3*t*(inv*inv);var b2=3*t*t*inv;a[i]=(tan1*b1,tan2*b2);
        }
        var c00=0.0;var c01=0.0;var c11=0.0;var x0=0.0;var x1=0.0;var last=p[^1];
        for(var i=0;i<p.Count;i++)
        {
            c00+=Dot(a[i].A1,a[i].A1);c01+=Dot(a[i].A1,a[i].A2);c11+=Dot(a[i].A2,a[i].A2);
            var t=u[i];var inv=1-t;var b0=inv*inv*inv;var b1=3*t*(inv*inv);var b2=3*t*t*inv;var b3=t*t*t;
            var tmp=p[i]-((p[0]*b0)+(p[0]*b1)+(last*b2)+(last*b3));
            x0+=Dot(a[i].A1,tmp);x1+=Dot(a[i].A2,tmp);
        }
        var det=c00*c11-c01*c01;var detX0=c00*x1-c01*x0;var detX1=x0*c11-x1*c01;
        var alphaL=Math.Abs(det)<1e-4?0:detX1/det;var alphaR=Math.Abs(det)<1e-4?0:detX0/det;
        var length=Distance(p[0],last);var epsilon=1e-6*length;
        if(alphaL<epsilon||alphaR<epsilon)
        {
            var dist=length/3;return new(p[0],p[0]+tan1*dist,last+tan2*dist,last);
        }
        return new(p[0],p[0]+tan1*alphaL,last+tan2*alphaR,last);
    }
    private static (double Error,int Index) MaxError(IReadOnlyList<PointF64> p,IReadOnlyList<double> u,Curve c)
    {
        var max=0.0;var index=0;
        for(var i=0;i<p.Count;i++){var offset=p[i]-At(c,u[i]);var error=Dot(offset,offset);if(error>max){max=error;index=i;}}
        return (Math.Sqrt(max),index);
    }
    private static List<double> Reparameterize(IReadOnlyList<PointF64> p,IReadOnlyList<double> u,Curve c)
    {
        var result=new List<double>(u.Count);foreach(var (point,t) in p.Zip(u))result.Add(Newton(c,point,t));return result;
    }
    private static double Newton(Curve c,PointF64 point,double t)
    {
        var q=At(c,t);var q1=(c.C1-c.Start)*3;var q2=(c.C2-c.C1)*3;var q3=(c.End-c.C2)*3;
        var qn1=(q2-q1)*2;var qn2=(q3-q2)*2;
        var d1=Lerp(Lerp(q1,q2,t),Lerp(q2,q3,t),t);var d2=Lerp(qn1,qn2,t);
        var delta=q-point;var denominator=Dot(d1,d1)+Dot(delta,d2);
        return denominator==0?t:t-Dot(delta,d1)/denominator;
    }
    private static PointF64 At(Curve c,double t)
    {
        var t2=t*t;var t3=t2*t;var inv=1-t;var inv2=inv*inv;var inv3=inv2*inv;
        // Match flo_curves 0.3.1's basis.rs: the point is scaled by 3 before
        // the remaining scalar products, so regrouping the coefficient changes
        // fitted control points by an ULP on some paths.
        return c.Start*inv3+c.C1*3*inv2*t+c.C2*3*inv*t2+c.End*t3;
    }
    private static PointF64 Lerp(PointF64 a,PointF64 b,double t)=>a*(1-t)+b*t;
    private static PointF64 Unit(PointF64 p){var len=Math.Sqrt(Dot(p,p));return len==0?default:p*(1/len);}
    private static double Dot(PointF64 a,PointF64 b)
    {
        // Coordinate::dot in flo_curves 0.3.1 accumulates one component at
        // a time; keep those roundings rather than expressing the sum as one
        // combined expression.
        var result=0.0;result+=a.X*b.X;result+=a.Y*b.Y;return result;
    }
    private static double Distance(PointF64 a,PointF64 b){var d=a-b;return Math.Sqrt(Dot(d,d));}
}
