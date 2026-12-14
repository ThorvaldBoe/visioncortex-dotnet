use visioncortex::{BinaryImage, Color, ColorImage, ShapeEncoding, ShapeEncodingString};

fn serialize(name: &str, encoding: ShapeEncoding, size: usize) -> (String, Vec<bool>) {
    let layers = encoding.seq.iter().map(|layer| layer.iter().map(|bit| if bit { '1' } else { '0' }).collect::<String>()).collect::<Vec<_>>().join("/");
    let bits: Vec<bool> = encoding.bits().iter().collect();
    let bitstring = ShapeEncoding::bits_to_bitstring(&encoding.bits());
    let hex = encoding.hexstring().unwrap().clone();
    let trim = encoding.hexstring_trim().unwrap().clone();
    let decoded = ShapeEncoding::decode_from(&ShapeEncodingString::Hex(hex.clone())).image.to_string()
        .trim_end_matches('\n').replace('\n', "/");
    (format!("{name}|{size}|{layers}|{bitstring}|{hex}|{trim}|{decoded}"), bits)
}

fn binary(name: &str, source: &str) -> (String, Vec<bool>) {
    let image = BinaryImage::from_string(source);
    let (encoding, size) = ShapeEncoding::encode_binary_image_as_shape_encoding(&image);
    serialize(name, encoding, size)
}

fn binary_pattern(name: &str, width: usize, height: usize) -> (String, Vec<bool>) {
    let mut image = BinaryImage::new_w_h(width, height);
    for y in 0..height {
        for x in 0..width {
            image.set_pixel(x, y, (x * 17 + y * 29 + x * y * 3) % 13 < 6);
        }
    }
    let (encoding, size) = ShapeEncoding::encode_binary_image_as_shape_encoding(&image);
    serialize(name, encoding, size)
}

fn main() {
    for (name, source) in [
        ("one", "*"),
        ("two-diagonal", "*-\n-*"),
        ("four-diagonal", "*---\n-*--\n--*-\n---*"),
        ("four-mixed", "*-**\n-**-\n*--*\n--**"),
    ] {
        let (line, _) = binary(name, source);
        println!("{line}");
    }

    for (name, width, height) in [("odd-3x5", 3, 5), ("odd-17x11", 17, 11), ("odd-29x31", 29, 31)] {
        println!("{}", binary_pattern(name, width, height).0);
    }

    let mut gray = ColorImage::new_w_h(4, 4);
    for y in 0..4 { for x in 0..4 {
        let value = match (x / 2, y / 2) { (0,0)=>127,(1,0)=>63,(0,1)=>191,_=>0 };
        gray.set_pixel(x, y, &Color::new(value, value, value));
    }}
    let (gray_encoding, gray_size) = ShapeEncoding::encode_grayscale_image_as_shape_encoding_and_size(&gray);
    println!("{}", serialize("grayscale", gray_encoding, gray_size).0);

    let mut irregular_gray = ColorImage::new_w_h(13, 9);
    for y in 0..9 {
        for x in 0..13 {
            let value = ((x * 37 + y * 53 + x * y * 11) % 256) as u8;
            irregular_gray.set_pixel(x, y, &Color::new(value, value, value));
        }
    }
    let (irregular_encoding, irregular_size) = ShapeEncoding::encode_grayscale_image_as_shape_encoding_and_size(&irregular_gray);
    println!("{}", serialize("grayscale-odd-13x9", irregular_encoding, irregular_size).0);

    let (upscaled, bits8) = binary("eight-upscaled", "**--****\n**--****\n--****--\n--****--\n**----**\n**----**\n----****\n----****");
    println!("{upscaled}");
    let (_, bits4) = binary("four-mixed", "*-**\n-**-\n*--*\n--**");
    let pairs = [
        ("bit-same", ShapeEncodingString::Bit("1".into()), ShapeEncodingString::Bit("1".into())),
        ("bit-prefix", ShapeEncodingString::Bit("10010".into()), ShapeEncodingString::Bit("10001".into())),
        ("bit-weighted", ShapeEncodingString::Bit("10010".into()), ShapeEncodingString::Bit("00001".into())),
        ("hex-pair", ShapeEncodingString::Hex("5051040".into()), ShapeEncodingString::Hex("5051000".into())),
    ];
    for (name, a, b) in pairs { println!("{name}|{}", a.diff(&b)); }
    let a = ShapeEncoding::bitstring_to_bits("10010");
    let b = ShapeEncoding::bitstring_to_bits("00001");
    println!("diff-layers|{}", (0..3).map(|layer| ShapeEncoding::shape_encoding_diff_layer(&a, &b, layer).to_string()).collect::<Vec<_>>().join(","));
    println!("upscale-prefix|{}", bits4.iter().zip(bits8.iter()).take(bits4.len()).map(|(a,b)| if a == b {'1'} else {'0'}).collect::<String>());
}
