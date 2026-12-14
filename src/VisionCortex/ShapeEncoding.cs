namespace VisionCortex;

public abstract record ShapeEncodingString
{
    private ShapeEncodingString() { }
    public sealed record Hex(string Value) : ShapeEncodingString;
    public sealed record Bit(string Value) : ShapeEncodingString;
    public string Unwrap() => this switch { Hex h=>h.Value,Bit b=>b.Value,_=>throw new InvalidOperationException() };
    public ulong Diff(ShapeEncodingString other)=>ShapeEncoding.ShapeEncodingDiff(this,other);
}

/// <summary>Hierarchical, spiral ordered binary shape encoding from VisionCortex 0.9.3.</summary>
public sealed class ShapeEncoding
{
    public List<List<bool>> Seq { get; }
    public ShapeEncoding() : this([]) { }
    public ShapeEncoding(IEnumerable<IEnumerable<bool>> sequence)=>Seq=sequence.Select(static layer=>layer.ToList()).ToList();

    public static ShapeEncoding EncodeAsShapeEncoding(ISampler sampler)
    {
        ArgumentNullException.ThrowIfNull(sampler);
        var size=sampler.Size;var layers=LayerFromArea(checked(size*size));var square=size;var number=1;var seq=new List<List<bool>>();
        for(var layer=0;layer<layers;layer++)
        {
            var bits=new List<bool>();var grid=1<<(PowOfTwo(number)>>1);
            var exponent=Math.Max(PowOfTwo(square)*2,1);var half=1<<(exponent-1);var bitLength=exponent;
            foreach(var point in new SpiralWalker(grid))
            {
                var x=checked(point.X*square);var y=checked(point.Y*square);
                var value=sampler.Sample(x,y,checked(x+square),checked(y+square));
                if(value>half)value--;
                for(var cursor=bitLength-1;cursor>=0;cursor--)bits.Add(((value>>cursor)&1)!=0);
            }
            seq.Add(bits);square>>=1;number=checked(number<<2);
        }
        return new(seq);
    }

    public static ShapeEncodingString EncodeBinaryImage(BinaryImage image)=>EncodeBinaryImageAsHexEncoding(image).Encoding;
    public static (ShapeEncodingString Encoding,int EncoderSize) EncodeBinaryImageAsHexEncoding(BinaryImage image)
    {
        var (encoding,size)=EncodeBinaryImageAsShapeEncoding(image);return (encoding.HexString(),size);
    }
    public static (ShapeEncoding Encoding,int EncoderSize) EncodeBinaryImageAsShapeEncoding(BinaryImage image)
    {
        var max=Math.Max(image.Width,image.Height);var size=1<<NextPowOfFour(checked(max*max));
        var sampler=new BinaryImageSampler(image,size);return (EncodeAsShapeEncoding(sampler),size);
    }
    public static (ShapeEncoding Encoding,int EncoderSize) EncodeGrayscaleImageAsShapeEncodingAndSize(ColorImage image)
    {
        var max=Math.Max(image.Width,image.Height);var size=1<<NextPowOfFour(checked(max*max));
        return (EncodeAsShapeEncoding(new GrayscaleSampler(image,size)),size);
    }
    public static ShapeEncodingString EncodeGrayscaleImage(ColorImage image)=>EncodeGrayscaleImageAsShapeEncodingAndSize(image).Encoding.HexString();

    public static Shape DecodeFrom(ShapeEncodingString encoding) => encoding switch
    {
        ShapeEncodingString.Hex hex=>new Shape(BitsToBinaryImage(HexStringToBits(hex.Value))),
        _=>throw new NotSupportedException("VisionCortex decodes only hexadecimal shape encodings."),
    };
    public static BinaryImage BitsToBinaryImage(IReadOnlyList<bool> bits)=>BitsToBinaryImageWithLimit(bits,bits.Count);
    public static BinaryImage BitsToBinaryImageWithLimit(IReadOnlyList<bool> bits,int limit)
    {
        if(limit<0||limit>bits.Count)throw new ArgumentOutOfRangeException(nameof(limit));
        var size=SizeFromLength(limit);var area=checked(size*size);var offset=limit-area;var image=new BinaryImage(size,size);
        var i=0;foreach(var p in new SpiralWalker(size))image.SetPixel(p.X,p.Y,bits[i+++offset]);
        return image;
    }
    public static BinaryImage BitsToBinaryImageWithLimit(IReadOnlyList<bool> bits,nuint limit)
    {
        if(limit>(nuint)bits.Count)throw new ArgumentOutOfRangeException(nameof(limit));
        return BitsToBinaryImageWithLimit(bits,(int)limit);
    }

    public List<bool> Bits()
    {
        var area=checked((int)Area());var bits=new List<bool>(checked((int)LengthFromArea((nuint)area)));if(Seq.Count==1)return [..Seq[0]];
        var level=2;
        while(level<=area)
        {
            for(var i=0;i<Seq.Count;i++)
            {
                var exp=1<<(i<<1);var mul=i==0?2:exp;var offset=PowOfTwo(level/mul);var stride=Seq[i].Count/exp;var il=mul*(1<<offset);
                if(level!=il||offset>=stride)continue;
                if(i<Seq.Count-1)
                {
                    var iexp=1<<((i+1)<<1);var iil=iexp*(1<<PowOfTwo(level/iexp));if(il>=iil)continue;
                }
                for(var j=0;j<exp;j++)bits.Add(Seq[i][j*stride+offset]);
            }
            level=checked(level<<1);
        }
        return bits;
    }
    public ShapeEncodingString BitString()=>new ShapeEncodingString.Bit(BitsToBitString(Bits()));
    public ShapeEncodingString HexString()
    {
        var bits=Bits();var text=BitsToHexString(bits);
        if(bits.Count%8 is >0 and <=4)text=text[..Math.Max(1,text.Length-1)];
        return new ShapeEncodingString.Hex(text);
    }
    public ShapeEncodingString HexStringTrim()
    {
        var bits=Bits();var text=BitsToHexString(bits);if(bits.Count%8!=0)text=text[..Math.Max(1,text.Length-2)];
        return new ShapeEncodingString.Hex(text);
    }
    public nuint Size()=>RustArithmetic.OneShiftLeftNUInt(RustArithmetic.SubtractNUInt((nuint)Seq.Count,1));
    public nuint Area()=>RustArithmetic.OneShiftLeftNUInt(RustArithmetic.MultiplyNUInt(RustArithmetic.SubtractNUInt((nuint)Seq.Count,1),2));
    public nuint Length()=>LengthFromArea(Area());

    public static List<bool> HexStringToBits(string text)
    {
        if(text.Length%2!=0)text+="0";
        var bytes=new List<byte>();for(var i=0;i<text.Length;i+=2)bytes.Add(Convert.ToByte(text.Substring(i,2),16));
        var bits=BytesToBits(bytes);
        if(bytes.Count==1&&(bytes[0]==0||bytes[0]==0x80))return [bits[0]];
        var length=HexStringToBitsLength(bits.Count);return bits.Take(length).ToList();
    }
    public static int HexStringToBitsLength(int paddedBitLength)=>paddedBitLength switch
    {
        8=>5,32=>25,112=>105,432=>425,1712=>1705,6832=>6825,27312=>27305,109232=>109225,
        _=>throw new NotSupportedException($"Unsupported hex encoding bit length {paddedBitLength}.")
    };
    public static List<bool> BitStringToBits(string text)
    {
        var length=text.Length;while(text.Length%8!=0)text+="0";
        var bytes=new List<byte>();for(var i=0;i<text.Length;i+=8)bytes.Add(Convert.ToByte(text.Substring(i,8),2));
        return BytesToBits(bytes).Take(length).ToList();
    }
    public static string BitsToBitString(IReadOnlyList<bool> bits)=>string.Concat(bits.Select(static b=>b?'1':'0'));
    public static string BitsToHexString(IReadOnlyList<bool> bits)
    {
        var bytes=BitsToBytes(bits);return string.Concat(bytes.Select(static b=>b.ToString("X2",System.Globalization.CultureInfo.InvariantCulture)));
    }
    public static int PowOfTwo(int n){var p=0;while(n>1){n>>=1;p++;}return p;}
    public static int PowOfFour(int n){var p=0;while(n>3){n>>=2;p++;}return p;}
    public static bool IsPowOfFour(int n)=>(1<<(2*PowOfFour(n)))==n;
    public static int NextPowOfFour(int n)=>PowOfFour(n)+(IsPowOfFour(n)?0:1);
    public static int LayerFromArea(int n)=>PowOfFour(n)+1;
    public static int LengthFromArea(int n)=>n switch {1=>1,4=>5,16=>25,64=>105,256=>425,1024=>1705,4096=>6825,16384=>27305,65536=>109225,_=>GetLengthFromArea(n)};
    public static int LengthFromSize(int n)=>LengthFromArea(checked(n*n));
    public static int AreaFromLength(int length)=>1<<PowOfTwo(length);
    public static int SizeFromLength(int length)=>1<<(PowOfTwo(length)>>1);
    public static int LayerShift(int layerArea)=>layerArea switch {1 or 4 or 16 or 64 or 256=>8,1024=>6,4096=>4,16384=>2,65536=>0,_=>throw new ArgumentOutOfRangeException(nameof(layerArea))};
    public static int NumLayers(int encoderSize)=>LayerFromArea(checked(encoderSize*encoderSize));

    public static nuint HexStringToBitsLength(nuint paddedBitLength)=>paddedBitLength switch
    {
        8=>5,32=>25,112=>105,432=>425,1712=>1705,6832=>6825,27312=>27305,109232=>109225,
        _=>throw new NotSupportedException($"Unsupported hex encoding bit length {paddedBitLength}.")
    };
    public static nuint PowOfTwo(nuint n){nuint p=0;while(n>1){n>>=1;p++;}return p;}
    public static nuint PowOfFour(nuint n){nuint p=0;while(n>3){n>>=2;p++;}return p;}
    public static bool IsPowOfFour(nuint n)
    {
        var shift=2*PowOfFour(n);
        if(shift>=(nuint)(IntPtr.Size*8))throw new OverflowException();
        return ((nuint)1<<(int)shift)==n;
    }
    public static nuint NextPowOfFour(nuint n)=>RustArithmetic.AddNUInt(PowOfFour(n),IsPowOfFour(n)?0u:1u);
    public static nuint LayerFromArea(nuint n)=>RustArithmetic.AddNUInt(PowOfFour(n),1);
    public static nuint LengthFromArea(nuint n)=>n switch
    {
        1=>1,4=>5,16=>25,64=>105,256=>425,1024=>1705,4096=>6825,16384=>27305,65536=>109225,
        _=>GetLengthFromArea(n)
    };
    public static nuint LengthFromSize(nuint n)=>LengthFromArea(RustArithmetic.MultiplyNUInt(n,n));
    public static nuint AreaFromLength(nuint length)=>NativePowerOfTwo(PowOfTwo(length));
    public static nuint SizeFromLength(nuint length)=>NativePowerOfTwo(PowOfTwo(length)>>1);
    public static uint LayerShift(nuint layerArea)=>layerArea switch {1 or 4 or 16 or 64 or 256=>8,1024=>6,4096=>4,16384=>2,65536=>0,_=>throw new ArgumentOutOfRangeException(nameof(layerArea))};
    public static nuint NumLayers(nuint encoderSize)=>LayerFromArea(RustArithmetic.MultiplyNUInt(encoderSize,encoderSize));

    public static ulong ShapeEncodingDiff(ShapeEncodingString left,ShapeEncodingString right)
    {
        if(left is ShapeEncodingString.Hex lh&&right is ShapeEncodingString.Hex rh)return ShapeEncodingDiffBits(HexStringToBits(lh.Value),HexStringToBits(rh.Value));
        if(left is ShapeEncodingString.Bit lb&&right is ShapeEncodingString.Bit rb)return ShapeEncodingDiffBits(BitStringToBits(lb.Value),BitStringToBits(rb.Value));
        throw new ArgumentException("Encoding types must match.");
    }
    public static ulong ShapeEncodingDiffBits(IReadOnlyList<bool> a,IReadOnlyList<bool> b)
    {
        var l=1;ulong diff=0;
        while(l<=65536)
        {
            var ll=LengthFromArea(l);if(a.Count<=ll-l&&b.Count<=ll-l){diff+=Remainder((ulong)(PowOfTwo(l)>>1));break;}
            ulong count=0;for(var i=0;i<l;i++){var ii=ll-l+i;var aa=ii<a.Count?a[ii]:ii%4==0;var bb=ii<b.Count?b[ii]:ii%4==1;if(aa!=bb)count++;}
            count=Math.Min(count,(ulong)Math.Max(l-1,1));diff+=count<<LayerShift(l);l<<=2;
        }
        return diff;
    }
    public static ulong ShapeEncodingDiffLayer(IReadOnlyList<bool> a,IReadOnlyList<bool> b,int layer)
    {
        var l=1<<(layer<<1);var ll=LengthFromArea(l);ulong count=0;
        for(var i=0;i<l;i++){var ii=ll-l+i;var aa=ii<a.Count?a[ii]:ii%4==0;var bb=ii<b.Count?b[ii]:ii%4==1;if(aa!=bb)count++;}
        count=Math.Min(count,(ulong)Math.Max(l-1,1));return count<<LayerShift(l);
    }
    public static ulong ShapeEncodingDiffLayer(IReadOnlyList<bool> a,IReadOnlyList<bool> b,nuint layer)
    {
        if(layer>8)throw new ArgumentOutOfRangeException(nameof(layer));
        return ShapeEncodingDiffLayer(a,b,(int)layer);
    }

    private static int GetLengthFromArea(int area){if(area<=4)return checked(area+area/4);return checked(area+area/4+GetLengthFromArea(area/4));}
    private static nuint GetLengthFromArea(nuint area)
    {
        if(area<=4)return RustArithmetic.AddNUInt(area,area/4);
        return RustArithmetic.AddNUInt(RustArithmetic.AddNUInt(area,area/4),GetLengthFromArea(area/4));
    }
    private static nuint NativePowerOfTwo(nuint exponent)
    {
        if(exponent>=(nuint)(IntPtr.Size*8))throw new OverflowException();
        return (nuint)1<<(int)exponent;
    }
    private static byte[] BitsToBytes(IReadOnlyList<bool> bits)
    {
        var bytes=new byte[(bits.Count+7)/8];for(var i=0;i<bits.Count;i++)if(bits[i])bytes[i/8]|=(byte)(1<<(7-i%8));return bytes;
    }
    private static List<bool> BytesToBits(IEnumerable<byte> bytes)
    {
        var bits=new List<bool>();foreach(var b in bytes)for(var i=7;i>=0;i--)bits.Add(((b>>i)&1)!=0);return bits;
    }
    private static ulong Remainder(ulong i)
    {
        ulong n=0;if(i<=0)n+=(1UL<<0)<<8;if(i<=1)n+=(1UL<<1)<<8;if(i<=2)n+=(1UL<<3)<<8;if(i<=3)n+=(1UL<<5)<<8;
        if(i<=4)n+=(1UL<<7)<<8;if(i<=5)n+=(1UL<<7)<<6;if(i<=6)n+=(1UL<<7)<<4;if(i<=7)n+=(1UL<<7)<<2;if(i<=8)n+=(1UL<<7);return n;
    }
}
