using System.Globalization;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ShapeEncodingTests
{
    [Fact]
    public void Native_usize_encoding_metadata_matches_pinned_debug_and_release_shift_behavior()
    {
        static string Capture(Func<nuint> operation)
        {
            try { return operation().ToString(System.Globalization.CultureInfo.InvariantCulture); }
            catch { return "panic"; }
        }
        var lines = new List<string>();
        foreach (var layers in new[] { 0, 1, 2, 31, 32, 33, 34, 64, 65, 66 })
        {
            var encoding = new ShapeEncoding(Enumerable.Range(0, layers).Select(static _ => Enumerable.Empty<bool>()));
            lines.Add($"layers={layers}|size={Capture(encoding.Size)}|area={Capture(encoding.Area)}|length={Capture(encoding.Length)}");
        }
        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string profile = "debug";
#else
        const string profile = "release";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeEncoding", $"metadata-usize-{profile}.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Native_usize_shape_encoding_helpers_match_pinned_debug_and_release_outputs()
    {
        static string Capture(Func<nuint> operation)
        {
            try { return operation().ToString(System.Globalization.CultureInfo.InvariantCulture); }
            catch { return "panic"; }
        }
        static string CaptureDiff(Func<ulong> operation)
        {
            try { return operation().ToString(CultureInfo.InvariantCulture); }
            catch { return "panic"; }
        }

        var max = nuint.MaxValue;
        var aboveI32 = unchecked((nuint)(1UL << 32));
        var lines = new List<string>
        {
            $"pow2-max={ShapeEncoding.PowOfTwo(max)}",
            $"pow4-max={ShapeEncoding.PowOfFour(max)}",
            $"is-pow4-max={ShapeEncoding.IsPowOfFour(max).ToString().ToLowerInvariant()}",
            $"next-pow4-max={ShapeEncoding.NextPowOfFour(max)}",
            $"layer-max={ShapeEncoding.LayerFromArea(max)}",
            $"length-area-max={Capture(() => ShapeEncoding.LengthFromArea(max))}",
            $"length-size-max={Capture(() => ShapeEncoding.LengthFromSize(max))}",
            $"area-length-max={Capture(() => ShapeEncoding.AreaFromLength(max))}",
            $"size-length-max={Capture(() => ShapeEncoding.SizeFromLength(max))}",
            $"num-layers-max={Capture(() => ShapeEncoding.NumLayers(max))}",
            $"length-area-2pow32={Capture(() => ShapeEncoding.LengthFromArea(aboveI32))}",
            $"length-size-2pow32={Capture(() => ShapeEncoding.LengthFromSize(aboveI32))}",
            $"hex-bit-length-max={Capture(() => ShapeEncoding.HexStringToBitsLength(max))}",
            $"layer-shift-max={Capture(() => ShapeEncoding.LayerShift(max))}"
        };
        var empty = Array.Empty<bool>();
        for (nuint layer = 0; layer <= 8; layer++)
            lines.Add($"diff-layer-{layer}={CaptureDiff(() => ShapeEncoding.ShapeEncodingDiffLayer(empty, empty, layer))}");
        lines.Add($"diff-layer-9={CaptureDiff(() => ShapeEncoding.ShapeEncodingDiffLayer(empty, empty, (nuint)9))}");
        var actual = string.Join('\n', lines) + "\n";
#if DEBUG
        const string profile = "debug";
#else
        const string profile = "release";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeEncoding", $"usize-{profile}.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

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
        Assert.Equal((nuint)2,encoding.Size());Assert.Equal((nuint)5,encoding.Length());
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

    [Fact]
    public void Pinned_shape_encoding_oracle_matches_all_layers_strings_decode_and_diffs()
    {
        static (string Line, bool[] Bits) Serialize(string name, ShapeEncoding encoding, int size)
        {
            var layers = string.Join('/', encoding.Seq.Select(ShapeEncoding.BitsToBitString));
            var bits = encoding.Bits();
            var bitString = ShapeEncoding.BitsToBitString(bits);
            var hex = encoding.HexString().Unwrap();
            var trim = encoding.HexStringTrim().Unwrap();
            var decoded = ShapeEncoding.DecodeFrom(new ShapeEncodingString.Hex(hex)).Image.ToString()
                .Replace("\r", "").Replace("\n", "/").TrimEnd('/');
            return ($"{name}|{size}|{layers}|{bitString}|{hex}|{trim}|{decoded}", bits.ToArray());
        }

        static (string Line, bool[] Bits) Binary(string name, string source)
        {
            var image = BinaryImage.FromString(source);
            var (encoding, size) = ShapeEncoding.EncodeBinaryImageAsShapeEncoding(image);
            return Serialize(name, encoding, size);
        }

        static (string Line, bool[] Bits) BinaryPattern(string name, int width, int height)
        {
            var image = new BinaryImage(width, height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                image.SetPixel(x, y, (x * 17 + y * 29 + x * y * 3) % 13 < 6);
            var (encoding, size) = ShapeEncoding.EncodeBinaryImageAsShapeEncoding(image);
            return Serialize(name, encoding, size);
        }

        var rows = new List<string>();
        foreach (var (name, source) in new[]
        {
            ("one", "*"),
            ("two-diagonal", "*-\n-*"),
            ("four-diagonal", "*---\n-*--\n--*-\n---*"),
            ("four-mixed", "*-**\n-**-\n*--*\n--**"),
        }) rows.Add(Binary(name, source).Line);

        foreach (var (name, width, height) in new[]
        {
            ("odd-3x5", 3, 5), ("odd-17x11", 17, 11), ("odd-29x31", 29, 31),
        }) rows.Add(BinaryPattern(name, width, height).Line);

        var gray = new ColorImage(4, 4);
        for (var y = 0; y < 4; y++)
        for (var x = 0; x < 4; x++)
        {
            var value = (x / 2, y / 2) switch { (0,0)=>127,(1,0)=>63,(0,1)=>191,_=>0 };
            gray.SetPixel(x, y, new Color((byte)value, (byte)value, (byte)value));
        }
        var (grayEncoding, graySize) = ShapeEncoding.EncodeGrayscaleImageAsShapeEncodingAndSize(gray);
        rows.Add(Serialize("grayscale", grayEncoding, graySize).Line);

        var irregularGray = new ColorImage(13, 9);
        for (var y = 0; y < irregularGray.Height; y++)
        for (var x = 0; x < irregularGray.Width; x++)
        {
            var value = (byte)((x * 37 + y * 53 + x * y * 11) % 256);
            irregularGray.SetPixel(x, y, new Color(value, value, value));
        }
        var (irregularEncoding, irregularSize) = ShapeEncoding.EncodeGrayscaleImageAsShapeEncodingAndSize(irregularGray);
        rows.Add(Serialize("grayscale-odd-13x9", irregularEncoding, irregularSize).Line);

        const string upscaledMask = "**--****\n**--****\n--****--\n--****--\n**----**\n**----**\n----****\n----****";
        var (upscaled, highBits) = Binary("eight-upscaled", upscaledMask);
        rows.Add(upscaled);

        (string Name, ShapeEncodingString Left, ShapeEncodingString Right)[] diffCases =
        {
            ("bit-same", new ShapeEncodingString.Bit("1"), new ShapeEncodingString.Bit("1")),
            ("bit-prefix", new ShapeEncodingString.Bit("10010"), new ShapeEncodingString.Bit("10001")),
            ("bit-weighted", new ShapeEncodingString.Bit("10010"), new ShapeEncodingString.Bit("00001")),
            ("hex-pair", new ShapeEncodingString.Hex("5051040"), new ShapeEncodingString.Hex("5051000")),
        };
        foreach (var (name, left, right) in diffCases) rows.Add($"{name}|{left.Diff(right)}");

        var a = ShapeEncoding.BitStringToBits("10010");
        var b = ShapeEncoding.BitStringToBits("00001");
        rows.Add($"diff-layers|{string.Join(',', Enumerable.Range(0, 3).Select(layer => ShapeEncoding.ShapeEncodingDiffLayer(a, b, layer)))}");
        var lowBits = Binary("four-mixed", "*-**\n-**-\n*--*\n--**").Bits;
        rows.Add($"upscale-prefix|{string.Concat(lowBits.Zip(highBits.Take(lowBits.Length), (x,y) => x == y ? '1' : '0'))}");

        var actual = string.Join('\n', rows) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeEncoding", "full-output.snap"));
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Shape_encoding_parsers_match_pinned_valid_and_failure_edges()
    {
        static string Capture(Action operation)
        {
            try { operation(); return "return"; }
            catch { return "panic"; }
        }

        static string Encode(BinaryImage image)
        {
            var (encoding, size) = ShapeEncoding.EncodeBinaryImageAsShapeEncoding(image);
            return $"{size}|{encoding.BitString().Unwrap()}|{encoding.HexString().Unwrap()}";
        }

        static string EncodeGrayscale(ColorImage image)
        {
            var (encoding, size) = ShapeEncoding.EncodeGrayscaleImageAsShapeEncodingAndSize(image);
            return $"{size}|{encoding.BitString().Unwrap()}|{encoding.HexString().Unwrap()}";
        }

        static string DecodeLimit(IReadOnlyList<bool> bits, nuint limit)
        {
            var image = ShapeEncoding.BitsToBinaryImageWithLimit(bits, limit);
            var rows = Enumerable.Range(0, image.Height).Select(y => string.Concat(
                Enumerable.Range(0, image.Width).Select(x => image.GetPixel(x, y) ? '1' : '0')));
            return $"{image.Width}x{image.Height}:{string.Join('/', rows)}";
        }

        var aboveMaximum = string.Concat(Enumerable.Repeat("00", 13655));
        var output = new[]
        {
            $"hex-empty={Capture(() => ShapeEncoding.HexStringToBits(""))}",
            $"hex-invalid-digit={Capture(() => ShapeEncoding.HexStringToBits("G0"))}",
            $"hex-unsupported-length={Capture(() => ShapeEncoding.HexStringToBits("1234"))}",
            $"hex-over-maximum={Capture(() => ShapeEncoding.HexStringToBits(aboveMaximum))}",
            $"hex-one-digit={ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("A"))}",
            $"hex-eight-one-digit={ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("8"))}",
            $"hex-zero-nibble={ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("0"))}",
            $"hex-zero-byte={ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("00"))}",
            $"hex-one-byte={ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("80"))}",
            $"hex-lowercase={ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("a"))}",
            $"hex-short-supported={ShapeEncoding.BitsToBitString(ShapeEncoding.HexStringToBits("00000000"))}",
            $"hex-invalid-prefix={Capture(() => ShapeEncoding.HexStringToBits("0x"))}",
            $"hex-whitespace={Capture(() => ShapeEncoding.HexStringToBits(" 8"))}",
            $"hex-extra-byte-unsupported={Capture(() => ShapeEncoding.HexStringToBits("8000"))}",
            $"bit-empty={ShapeEncoding.BitsToBitString(ShapeEncoding.BitStringToBits(""))}",
            $"bit-zero={ShapeEncoding.BitsToBitString(ShapeEncoding.BitStringToBits("0"))}",
            $"bit-one={ShapeEncoding.BitsToBitString(ShapeEncoding.BitStringToBits("1"))}",
            $"bit-nine={ShapeEncoding.BitsToBitString(ShapeEncoding.BitStringToBits("000000001"))}",
            $"bit-invalid-digit={Capture(() => ShapeEncoding.BitStringToBits("102"))}",
            $"bit-whitespace={Capture(() => ShapeEncoding.BitStringToBits("1 0"))}",
            $"decode-from-bit={Capture(() => ShapeEncoding.DecodeFrom(new ShapeEncodingString.Bit("10101")))}",
            $"diff-mismatched-type={Capture(() => new ShapeEncodingString.Bit("1").Diff(new ShapeEncodingString.Hex("8")))}",
            $"encode-empty={Encode(new BinaryImage(0, 0))}",
            $"encode-zero-width={Encode(new BinaryImage(0, 3))}",
            $"encode-zero-height={Encode(new BinaryImage(3, 0))}",
            $"grayscale-empty={EncodeGrayscale(new ColorImage(0, 0))}",
            $"grayscale-zero-width={EncodeGrayscale(new ColorImage(0, 3))}",
            $"grayscale-zero-height={EncodeGrayscale(new ColorImage(3, 0))}",
            $"decode-limit-one={DecodeLimit(ShapeEncoding.BitStringToBits("10101"), (nuint)1)}",
            $"decode-limit-partial={DecodeLimit(ShapeEncoding.BitStringToBits("10101"), (nuint)3)}",
            $"decode-limit-full={DecodeLimit(ShapeEncoding.BitStringToBits("10101"), (nuint)5)}",
            $"decode-limit-empty={Capture(() => ShapeEncoding.BitsToBinaryImageWithLimit(ShapeEncoding.BitStringToBits("10101"), (nuint)0))}",
            $"decode-limit-too-long={Capture(() => ShapeEncoding.BitsToBinaryImageWithLimit(ShapeEncoding.BitStringToBits("10101"), (nuint)6))}"
        };

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeEncoding", "parser-edges.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, string.Join("\n", output) + "\n");
    }

    [Fact]
    public void Maximum_supported_shape_encoding_matches_every_bit_and_decoded_pixel()
    {
        var hex = string.Concat(Enumerable.Repeat("0123456789ABCDEF", 1707))[..27308];
        var bits = ShapeEncoding.HexStringToBits(hex);
        Assert.Equal(109225, bits.Count);
        var image = ShapeEncoding.BitsToBinaryImage(bits);
        var actual = string.Join("\n", new[]
        {
            $"hex-length={hex.Length}",
            $"bit-length={bits.Count}",
            "[bits]",
            ShapeEncoding.BitsToBitString(bits),
            "[decoded-image]"
        }) + "\n" + image.ToString();

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeEncoding", "maximum-supported.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Encoder_grid_growth_above_maximum_decode_size_matches_pinned_full_hex_output()
    {
        static string Capture(Action operation)
        {
            try { operation(); return "return"; }
            catch { return "panic"; }
        }

        static string Encode(int width)
        {
            var image = new BinaryImage(width, 1);
            image.SetPixel(width - 1, 0, true);
            var (encoding, encoderSize) = ShapeEncoding.EncodeBinaryImageAsShapeEncoding(image);
            var bits = encoding.Bits();
            var hex = encoding.HexString().Unwrap();
            var decode = Capture(() => ShapeEncoding.DecodeFrom(new ShapeEncodingString.Hex(hex)));
            return string.Join('\n', new[]
            {
                $"input={width}x1 encoder-size={encoderSize} encoded-area={encoding.Area()} bit-length={bits.Count} hex-length={hex.Length}",
                $"decode-over-maximum={decode}",
                "[hex]",
                hex
            }) + "\n";
        }
        var actual = Encode(257) + Encode(513) + Encode(1025) + Encode(2049) + Encode(4097);
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "ShapeEncoding", "oversize-encoder.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }

}
