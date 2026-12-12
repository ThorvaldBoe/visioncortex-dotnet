using Xunit;

namespace VisionCortex.Tests;

public sealed class ShapeEncodingTests
{
    [Fact]
    public void Pinned_power_length_and_layer_functions_cover_supported_scales()
    {
        Assert.Equal(0,ShapeEncoding.PowOfTwo(0));Assert.Equal(3,ShapeEncoding.PowOfTwo(8));
        Assert.Equal(2,ShapeEncoding.PowOfFour(16));Assert.True(ShapeEncoding.IsPowOfFour(64));
        Assert.Equal(2,ShapeEncoding.NextPowOfFour(6));
        Assert.Equal(new[]{1,5,25,105,425},new[]{1,4,16,64,256}.Select(ShapeEncoding.LengthFromArea));
        Assert.Equal(3,ShapeEncoding.NumLayers(4));
    }

    [Fact]
    public void Two_by_two_encoding_matches_full_layer_and_bit_outputs()
    {
        var image=BinaryImage.FromString("*-\n-*\n");
        var encoding=ShapeEncoding.EncodeBinaryImageAsShapeEncoding(image).Encoding;
        Assert.Equal(2,encoding.Size());Assert.Equal(5,encoding.Length());
        Assert.Equal(new[]{true,false},encoding.Seq[0]);
        Assert.Equal(new[]{true,false,true,false},encoding.Seq[1]);
        Assert.Equal("11010",encoding.BitString().Unwrap());
        Assert.Equal("D0",encoding.HexString().Unwrap());
        Assert.Equal("D",encoding.HexStringTrim().Unwrap());
    }

    [Fact]
    public void Four_by_four_encoding_matches_pinned_sequence_bits_and_hex()
    {
        var image=BinaryImage.FromString("*---\n-*-\n--*-\n---*\n");
        var encoding=ShapeEncoding.EncodeAsShapeEncoding(new BinaryImageSampler(image,4));
        Assert.Equal(25,encoding.Bits().Count);
        Assert.Equal("0101000001010001000001000",encoding.BitString().Unwrap());
        Assert.Equal("5051040",encoding.HexString().Unwrap());
        Assert.Equal((new ShapeEncodingString.Hex("5051040"),4),ShapeEncoding.EncodeBinaryImageAsHexEncoding(image));
    }

    [Fact]
    public void Bit_hex_roundtrips_and_decode_match_pinned_examples()
    {
        Assert.Equal("1100110011100110000110011",ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("CCE6198")));
        Assert.Equal("10101",ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("A8")));
        Assert.Equal("01010",ShapeEncoding.BitsToBitString(ShapeEncoding.BitStringToBits("01010")));
        var image=BinaryImage.FromString("*---\n-*-\n----\n---*\n");
        var hex=ShapeEncoding.EncodeBinaryImage(image);
        Assert.Equal(image.ToString(),ShapeEncoding.DecodeFrom(hex).Image.ToString());
    }

    [Fact]
    public void Encoding_diff_uses_weighted_layers_and_partial_remainders()
    {
        Assert.Equal(54400UL,new ShapeEncodingString.Bit("1").Diff(new ShapeEncodingString.Bit("1")));
        var a=new ShapeEncodingString.Bit("10010");var b=new ShapeEncodingString.Bit("10001");
        Assert.Equal(54400UL,a.Diff(b)); // (2 << 8) + the pinned 2-bit prefix remainder weight.
        Assert.Equal(54656UL,new ShapeEncodingString.Bit("10010").Diff(new ShapeEncodingString.Bit("00001")));
        Assert.Equal(53376UL,new ShapeEncodingString.Bit("1101010101010011100011100").Diff(new ShapeEncodingString.Bit("1111010101011001100110101")));
        Assert.Throws<ArgumentException>(()=>new ShapeEncodingString.Bit("1").Diff(new ShapeEncodingString.Hex("8")));
    }

    [Fact]
    public void Grayscale_and_binary_coarse_layers_match_when_occupancy_matches()
    {
        var binary=BinaryImage.FromString("*-**\n-**-\n*-**\n--**\n");
        var gray=binary.ToColorImage();
        var bin=ShapeEncoding.EncodeAsShapeEncoding(new BinaryImageSampler(binary,4));
        var grayscale=ShapeEncoding.EncodeGrayscaleImageAsShapeEncodingAndSize(gray).Encoding;
        Assert.Equal(bin.Seq.SelectMany(x=>x).Take(12),grayscale.Seq.SelectMany(x=>x).Take(12));
    }

    [Fact]
    public void Coarse_encoding_is_prefix_stable_under_two_x_binary_upscale()
    {
        var low=BinaryImage.FromString("*-**\n-**-\n*--*\n--**\n");
        var high=new BinaryImage(8,8);
        for(var y=0;y<4;y++)for(var x=0;x<4;x++)if(low.GetPixel(x,y))
            for(var yy=0;yy<2;yy++)for(var xx=0;xx<2;xx++)high.SetPixel(x*2+xx,y*2+yy,true);
        var lowBits=ShapeEncoding.EncodeBinaryImageAsShapeEncoding(low).Encoding.Bits();
        var highBits=ShapeEncoding.EncodeBinaryImageAsShapeEncoding(high).Encoding.Bits();
        Assert.Equal(25,lowBits.Count);Assert.Equal(105,highBits.Count);
        Assert.Equal(lowBits,highBits.Take(lowBits.Count));
    }

    [Fact]
    public void Analog_grayscale_matches_binary_at_global_and_quadrant_layers()
    {
        var image=new ColorImage(4,4);
        for(var y=0;y<2;y++)for(var x=0;x<2;x++)image.SetPixel(x,y,new(127,127,127));
        for(var y=0;y<2;y++)for(var x=2;x<4;x++)image.SetPixel(x,y,new(63,63,63));
        for(var y=2;y<4;y++)for(var x=0;x<2;x++)image.SetPixel(x,y,new(191,191,191));
        for(var y=2;y<4;y++)for(var x=2;x<4;x++)image.SetPixel(x,y,new(0,0,0));
        var binary=BinaryImage.FromString("*-**\n-**-\n*-**\n--**\n");
        var gray=ShapeEncoding.EncodeAsShapeEncoding(new GrayscaleSampler(image,4));
        var bin=ShapeEncoding.EncodeAsShapeEncoding(new BinaryImageSampler(binary,4));
        Assert.Equal(bin.Seq[0],gray.Seq[0]);Assert.Equal(bin.Seq[1],gray.Seq[1]);Assert.NotEqual(bin.Seq[2],gray.Seq[2]);
    }
}
