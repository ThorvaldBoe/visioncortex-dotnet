namespace VisionCortex;

public interface ISampler
{
    int Size { get; }
    int Sample(int left, int top, int right, int bottom);
    nuint SizeUSize => (nuint)Size;
    nuint Sample(nuint left,nuint top,nuint right,nuint bottom) => (nuint)Sample(checked((int)left),checked((int)top),checked((int)right),checked((int)bottom));
}

public sealed class BinaryImageSampler : ISampler
{
    public BinaryImage Image { get; }
    public BinaryImageSampler(BinaryImage image) : this(image, Math.Max(image.Width,image.Height)) { }
    public BinaryImageSampler(BinaryImage image,int samplerSize) : this(image,samplerSize,default) { }
    public BinaryImageSampler(BinaryImage image,nuint samplerSize) : this(image,MaterializeSquareSize(samplerSize),default) { }
    public BinaryImageSampler(BinaryImage image,nuint samplerSize,BoundingRect crop) : this(image,MaterializeSquareSize(samplerSize),crop) { }
    public BinaryImageSampler(BinaryImage image,int samplerSize,BoundingRect crop)
    {
        if(crop.Width!=crop.Height)throw new ArgumentException("Crop region must be square.",nameof(crop));
        if(crop.IsEmpty&&image.Width==image.Height&&image.Width==samplerSize)Image=image.Clone();
        else if(!crop.IsEmpty&&crop.Width==samplerSize&&crop.Height==samplerSize)Image=image.CropWithRect(crop);
        else Image=ResampleSquareImage(image,crop,samplerSize);
    }
    public int Size=>Image.Width;
    public nuint SizeUSize=>(nuint)Image.Width;
    public BoundingRect BoundingRect=>Image.GetBoundingRect();
    public int Sample(int left,int top,int right,int bottom)
    {
        var count=0;
        for(var y=top;y<bottom;y++)for(var x=left;x<right;x++)if(Image.GetPixel(x,y))count++;
        return count;
    }
    public nuint Sample(nuint left,nuint top,nuint right,nuint bottom)
    {
        nuint count=0;
        for(var y=top;y<bottom;y=RustArithmetic.AddNUInt(y,1))
        for(var x=left;x<right;x=RustArithmetic.AddNUInt(x,1))
        {
            var index=RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt(y,(nuint)Image.Width),x);
            if(index>=(nuint)Image.Pixels.Count)throw new IndexOutOfRangeException();
            if(Image.Pixels[(int)index])count=RustArithmetic.AddNUInt(count,1);
        }
        return count;
    }
    public static BinaryImage ResampleSquareImage(BinaryImage image,BoundingRect crop,int newSize)
    {
        var result=new BinaryImage(newSize,newSize);if(newSize==0)return result;
        if(crop.IsEmpty)crop=new(0,0,image.Width,image.Height);
        var imageSize=Math.Max(crop.Width,crop.Height);var ox=(imageSize-crop.Width)>>1;var oy=(imageSize-crop.Height)>>1;
        for(var y=0;y<newSize;y++)for(var x=0;x<newSize;x++)
        {
            var xx=RustArithmetic.AddI32(RustArithmetic.SubtractI32(RustArithmetic.DivideI32(RustArithmetic.MultiplyI32(x,imageSize),newSize),ox),crop.Left);
            var yy=RustArithmetic.AddI32(RustArithmetic.SubtractI32(RustArithmetic.DivideI32(RustArithmetic.MultiplyI32(y,imageSize),newSize),oy),crop.Top);
            result.SetPixel(x,y,image.GetPixelSafe(xx,yy));
        }
        return result;
    }
    public static BinaryImage ResampleSquareImage(BinaryImage image,BoundingRect crop,nuint newSize) =>
        ResampleSquareImage(image,crop,MaterializeSquareSize(newSize));
    public static BinaryImage ResampleImage(BinaryImage image,int width,int height)=>ResampleImageWithCrop(image,default,width,height);
    public static BinaryImage ResampleImage(BinaryImage image,nuint width,nuint height)=>ResampleImageWithCrop(image,default,width,height);
    public static BinaryImage ResampleImageWithCrop(BinaryImage image,BoundingRect crop,nuint width,nuint height)
    {
        var (materializedWidth,materializedHeight)=MaterializeDimensions(width,height);
        return ResampleImageWithCrop(image,crop,materializedWidth,materializedHeight);
    }
    public static BinaryImage ResampleImageWithCrop(BinaryImage image,BoundingRect crop,int width,int height)
    {
        var result=new BinaryImage(width,height);
        ResampleImageWithCropToImage(image,crop,result,new(0,0,width,height));
        return result;
    }
    public static void ResampleImageWithCropToImage(BinaryImage source,BoundingRect sourceRect,BinaryImage destination,BoundingRect destinationRect)
        =>ResampleImageWithCropToImageOverlay(source,sourceRect,destination,destinationRect,false);
    public static void ResampleImageWithCropToImageOverlay(BinaryImage source,BoundingRect sourceRect,BinaryImage destination,BoundingRect destinationRect,bool overlay)
    {
        if(sourceRect.IsEmpty)sourceRect=new(0,0,source.Width,source.Height);
        for(var y=0;y<destinationRect.Height;y++)for(var x=0;x<destinationRect.Width;x++)
        {
            var xx=RustArithmetic.AddI32(RustArithmetic.DivideI32(RustArithmetic.MultiplyI32(x,sourceRect.Width),destinationRect.Width),sourceRect.Left);
            var yy=RustArithmetic.AddI32(RustArithmetic.DivideI32(RustArithmetic.MultiplyI32(y,sourceRect.Height),destinationRect.Height),sourceRect.Top);
            var pixel=source.GetPixelSafe(xx,yy);
            if(!overlay||pixel)destination.SetPixel(RustArithmetic.AddI32(destinationRect.Left,x),RustArithmetic.AddI32(destinationRect.Top,y),pixel);
        }
    }
    private static int MaterializeSquareSize(nuint size)
    {
        _=RustArithmetic.MultiplyNUInt(size,size);
        return checked((int)size);
    }
    private static (int Width,int Height) MaterializeDimensions(nuint width,nuint height)
    {
        _=RustArithmetic.MultiplyNUInt(width,height);
        return (checked((int)width),checked((int)height));
    }
}

public sealed class GrayscaleSampler : ISampler
{
    private readonly byte[] _red;
    public int Size { get; }
    public nuint SizeUSize=>(nuint)Size;
    public GrayscaleSampler(ColorImage image,nuint size) : this(image,MaterializeSize(size)) { }
    public GrayscaleSampler(ColorImage image,int size)
    {
        Size=size;_red=new byte[checked(size*size)];
        if(image.Width==size&&image.Height==size)
        { for(var i=0;i<_red.Length;i++)_red[i]=image.GetPixelAt(i).R; return; }
        Array.Fill(_red,(byte)255);if(size==0)return;
        var imageSize=Math.Max(image.Width,image.Height);var ox=(imageSize-image.Width)/2;var oy=(imageSize-image.Height)/2;
        for(var y=0;y<size;y++)for(var x=0;x<size;x++)
        {
            var xx=x*imageSize/size-ox;var yy=y*imageSize/size-oy;
            if((uint)xx<(uint)image.Width&&(uint)yy<(uint)image.Height)_red[y*size+x]=image.GetPixel(xx,yy).R;
        }
    }
    public int Sample(int left,int top,int right,int bottom)
    {
        uint sum=0;
        for(var y=top;y<bottom;y++)for(var x=left;x<right;x++)
        {
            var index=(long)y*Size+x;
            if(index<0||index>=_red.Length)throw new IndexOutOfRangeException();
            sum=RustArithmetic.AddU32(sum,(uint)(255-_red[(int)index]));
        }
        return (int)(sum/255);
    }
    public nuint Sample(nuint left,nuint top,nuint right,nuint bottom)
    {
        uint sum=0;
        for(var y=top;y<bottom;y=RustArithmetic.AddNUInt(y,1))
        for(var x=left;x<right;x=RustArithmetic.AddNUInt(x,1))
        {
            var index=RustArithmetic.AddNUInt(RustArithmetic.MultiplyNUInt(y,(nuint)Size),x);
            if(index>=(nuint)_red.Length)throw new IndexOutOfRangeException();
            sum=RustArithmetic.AddU32(sum,(uint)(255-_red[(int)index]));
        }
        return (nuint)(sum/255);
    }
    private static int MaterializeSize(nuint size)
    {
        _=RustArithmetic.MultiplyNUInt(size,size);
        return checked((int)size);
    }
}
