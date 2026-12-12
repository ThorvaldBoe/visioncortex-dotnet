namespace VisionCortex;

public static class Rasterizers
{
    public static IEnumerable<PointI32> Bresenham(PointI32 start,PointI32 end)
    {
        var dx=end.X-start.X;var dy=end.Y-start.Y;var adx=Math.Abs(dx);var ady=Math.Abs(dy);
        var sx=dx>0?1:-1;var sy=dy>0?1:-1;var x=start.X;var y=start.Y;var eps=0;var horizontal=adx>ady;
        if(horizontal)
        {
            while(sx<0?x>=end.X:x<=end.X){yield return new(x,y);eps+=ady;if((eps<<1)>=adx){y+=sy;eps-=adx;}x+=sx;}
        }
        else
        {
            while(sy<0?y>=end.Y:y<=end.Y){yield return new(x,y);eps+=adx;if((eps<<1)>=ady){x+=sx;eps-=ady;}y+=sy;}
        }
    }
    public static IEnumerable<PointI32> WalkTriangle(PointI32 a,PointI32 b,PointI32 c)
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
