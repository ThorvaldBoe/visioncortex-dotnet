namespace VisionCortex;

/// <summary>A conceptual object represented by a binary image.</summary>
public sealed partial class Shape
{
    public BinaryImage Image { get; }
    public Shape(BinaryImage image) => Image = image ?? throw new ArgumentNullException(nameof(image));
    public static Shape From(BinaryImage image) => new(image);
    public BoundingRect Rect => new(0, 0, Image.Width, Image.Height);

    public static Shape Circle(int width, int height)
    {
        var diameter = Math.Min(width, height);
        var radius = diameter / 2;
        var limit = radius + diameter % 2;
        var cx = width / 2; var cy = height / 2;
        var image = new BinaryImage(width, height);
        for (var yy = -radius; yy <= radius; yy++)
        for (var xx = -radius; xx <= radius; xx++)
            if (Math.Floor(Math.Sqrt((double)xx * xx + (double)yy * yy) + 0.5) < limit)
                image.SetPixel(cx + xx, cy + yy, true);
        return new(image);
    }

    public static Shape Circle(nuint width,nuint height) => width == 0 || height == 0
        ? new(new BinaryImage(width,height))
        : Circle(checked((int)width),checked((int)height));

    public static Shape Ellipse(int width, int height)
    {
        var rx2 = (double)((long)width * width / 4); var ry2 = (double)((long)height * height / 4);
        var cx = width / 2; var cy = height / 2;
        var image = new BinaryImage(width, height);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var dx = (double)(x - cx); var dy = (double)(y - cy);
            if (Math.Sqrt(dx * dx / rx2 + dy * dy / ry2) < 1.0) image.SetPixel(x, y, true);
        }
        return new(image);
    }

    public static Shape Ellipse(nuint width,nuint height)
    {
        if (width == 0 || height == 0)
        {
            _ = RustArithmetic.MultiplyNUInt(width,width) / 4;
            _ = RustArithmetic.MultiplyNUInt(height,height) / 4;
            return new(new BinaryImage(width,height));
        }
        return Ellipse(checked((int)width),checked((int)height));
    }

    public static Shape RoundedRect(BoundingRect rect, int radius)
    {
        var width = rect.Width; var height = rect.Height;
        var w = (double)width; var h = (double)height;
        var r = Math.Max(0, Math.Min(radius, Math.Min(w, h) / 2));
        var image = new BinaryImage(width, height);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            var px = x + 0.5; var py = y + 0.5;
            var nx = Math.Max(r, Math.Min(px, w-r)); var ny = Math.Max(r, Math.Min(py, h-r));
            var dx = px - nx; var dy = py - ny;
            if (dx * dx + dy * dy <= r * r) image.SetPixel(x, y, true);
        }
        return new(image);
    }

    /// <summary>Returns the outermost boundary layers up to depth, clearing deeper interior pixels.</summary>
    public static BinaryImage ErodeInterior(BinaryImage image, int depth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(depth);
        return ErodeInterior(image, (nuint)depth);
    }

    public static BinaryImage ErodeInterior(BinaryImage image, nuint depth)
    {
        var bin=image.CopyPixels();
        if(bin.Length==0)return new BinaryImage(image.WidthUSize,image.HeightUSize);
        var keep=new bool[bin.Length];var width=image.Width;var height=image.Height;
        for(nuint layer=0;layer<depth;layer++)
        {
            var boundary=new bool[bin.Length];var any=false;
            for(var y=0;y<height;y++)for(var x=0;x<width;x++)
            {
                var i=y*width+x;
                if(bin[i]&&(x==0||!bin[i-1]||x==width-1||!bin[i+1]||y==0||!bin[i-width]||y==height-1||!bin[i+width]))
                { boundary[i]=true;keep[i]=true;any=true; }
            }
            if(!any)break;
            for(var i=0;i<bin.Length;i++)if(boundary[i])bin[i]=false;
        }
        var result=new BinaryImage(width,height);
        for(var i=0;i<keep.Length;i++)if(keep[i])result.SetPixelIndex(i,true);
        return result;
    }

    public bool IsCircle()
    {
        var max=Math.Max(Image.Width,Image.Height);var min=Math.Min(Image.Width,Image.Height);
        return max-min<=max/4&&IsEllipse();
    }

    public bool IsEllipse()
    {
        if(Image.Width<=4&&Image.Height<=4)return false;
        var corners=(Image.GetPixel(0,0)?1:0)+(Image.GetPixel(Image.Width-1,0)?1:0)+
            (Image.GetPixel(Image.Width-1,Image.Height-1)?1:0)+(Image.GetPixel(0,Image.Height-1)?1:0);
        if(corners>1)return false;
        var threshold=(nuint)(checked(Image.Width*Image.Height)/2);
        var diff=Image.Diff(Ellipse(Image.Width,Image.Height).Image);
        return ClusteredDiff(diff,threshold);
    }

    public bool IsQuadrilateral()
    {
        var compound=Cluster.ImageToCompoundPath(default,Image,PathSimplifyMode.None);
        if(compound.Paths.Count==0)throw new InvalidOperationException("Shape has no outer contour.");
        compound.Paths.RemoveRange(1,compound.Paths.Count-1);
        var reduced=compound.Reduce(Math.Min(Image.Width,Image.Height));
        if(reduced.Paths.Count==0)return false;
        if(reduced.Paths[0] is not CompoundPathElement.IntegerPath outer||outer.Value.Count<4)
            throw new InvalidOperationException("Contour could not be reduced to a quadrilateral.");
        var path=outer.Value;var p0=new PointI32(path[0].X-1,path[0].Y);
        var p2=new PointI32(path[2].X,path[2].Y-1);
        var reference=new BinaryImage(Image.Width,Image.Height);
        Rasterizers.RasterizeTriangle(p0,new(path[1].X-1,path[1].Y-1),p2,reference);
        Rasterizers.RasterizeTriangle(p0,p2,new(path[3].X,path[1].Y-1),reference);
        return ClusteredDiff(Image.Diff(reference),(nuint)(checked(Image.Width*Image.Height)/6));
    }

    public bool IsIsoscelesTriangle()
    {
        if(Image.Width<3&&Image.Height<3)return false;
        var reference=new BinaryImage(Image.Width,Image.Height);
        Rasterizers.RasterizeTriangle(new(0,Image.Height),new(Image.Width/2,0),new(Image.Width,Image.Height),reference);
        return ClusteredDiff(Image.Diff(reference),(nuint)(checked(Image.Width*Image.Height)/3));
    }

    private static bool ClusteredDiff(BinaryImage diff,nuint threshold)
    {
        nuint sum=0;
        foreach(var cluster in diff.ToClusters(false).Items)
        {
            var weighted = RustArithmetic.SubtractNUInt(
                RustArithmetic.AddNUInt(1, RustArithmetic.MultiplyNUInt(3, cluster.Size)),
                RustArithmetic.MultiplyNUInt(2, (nuint)cluster.Boundary().Count));
            sum=RustArithmetic.AddNUInt(sum,weighted);
            if(sum>threshold)return false;
        }
        return true;
    }

    public BinaryImage ImageBoundary() => ImageBoundary(Image);
    public (BinaryImage Boundary, PointI32? First, uint Length) ImageBoundaryAndPositionLength() => ImageBoundaryAndPositionLength(Image);

    public static BinaryImage ImageBoundary(BinaryImage image) => ImageBoundaryAndPositionLength(image).Boundary;

    public static (BinaryImage Boundary, PointI32? First, uint Length) ImageBoundaryAndPositionLength(BinaryImage image)
    {
        var boundary = new BinaryImage(image.WidthUSize, image.HeightUSize);
        PointI32? first = null;
        uint length = 0;
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
        {
            if (!image.GetPixel(x, y) ||
                image.GetPixelSafe(x - 1, y) && image.GetPixelSafe(x + 1, y) &&
                image.GetPixelSafe(x, y - 1) && image.GetPixelSafe(x, y + 1)) continue;
            first ??= new PointI32(x, y);
            boundary.SetPixel(x, y, true);
            length++;
        }
        return (boundary, first, length);
    }

    public static List<PointI32> ImageBoundaryList(BinaryImage image) => ImageBoundaryListTranspose(image, false);

    public static List<PointI32> ImageBoundaryListTranspose(BinaryImage image, bool transpose)
    {
        var result = new List<PointI32>();
        var width = unchecked((int)image.WidthUSize);
        var height = unchecked((int)image.HeightUSize);
        if (transpose)
        {
            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++)
                if (IsBoundary(image, x, y)) result.Add(new(x, y));
        }
        else
        {
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                if (IsBoundary(image, x, y)) result.Add(new(x, y));
        }
        return result;
    }

    private static bool IsBoundary(BinaryImage image, int x, int y) => image.GetPixel(x, y) &&
        (!image.GetPixelSafe(x - 1, y) || !image.GetPixelSafe(x + 1, y) ||
         !image.GetPixelSafe(x, y - 1) || !image.GetPixelSafe(x, y + 1));
}
