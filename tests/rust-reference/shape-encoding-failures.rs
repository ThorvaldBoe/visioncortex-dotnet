use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, ColorImage, ShapeEncoding, ShapeEncodingString};

fn encode(image: &BinaryImage) -> String {
    let (encoding, size) = ShapeEncoding::encode_binary_image_as_shape_encoding(image);
    let bits = ShapeEncoding::bits_to_bitstring(&encoding.bits());
    format!("{size}|{bits}|{}", encoding.hexstring().unwrap())
}

fn encode_grayscale(image: &ColorImage) -> String {
    let (encoding, size) = ShapeEncoding::encode_grayscale_image_as_shape_encoding_and_size(image);
    let bits = ShapeEncoding::bits_to_bitstring(&encoding.bits());
    format!("{size}|{bits}|{}", encoding.hexstring().unwrap())
}

fn capture<T>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(_) => "return".to_owned(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let valid_odd_hex = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::hexstring_to_bits("A"));
    let valid_odd_eight = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::hexstring_to_bits("8"));
    let valid_zero_nibble = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::hexstring_to_bits("0"));
    let valid_zero_byte = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::hexstring_to_bits("00"));
    let valid_one_byte = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::hexstring_to_bits("80"));
    let valid_lowercase = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::hexstring_to_bits("a"));
    let valid_short_encoding = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::hexstring_to_bits("00000000"));
    let empty_bits = ShapeEncoding::bitstring_to_bits("");
    let one_bit = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::bitstring_to_bits("1"));
    let zero_bit = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::bitstring_to_bits("0"));
    let nine_bits = ShapeEncoding::bits_to_bitstring(&ShapeEncoding::bitstring_to_bits("000000001"));
    let above_maximum = "00".repeat(13655);
    println!("hex-empty={}", capture(|| ShapeEncoding::hexstring_to_bits("")));
    println!("hex-invalid-digit={}", capture(|| ShapeEncoding::hexstring_to_bits("G0")));
    println!("hex-unsupported-length={}", capture(|| ShapeEncoding::hexstring_to_bits("1234")));
    println!("hex-over-maximum={}", capture(|| ShapeEncoding::hexstring_to_bits(&above_maximum)));
    println!("hex-one-digit={valid_odd_hex}");
    println!("hex-eight-one-digit={valid_odd_eight}");
    println!("hex-zero-nibble={valid_zero_nibble}");
    println!("hex-zero-byte={valid_zero_byte}");
    println!("hex-one-byte={valid_one_byte}");
    println!("hex-lowercase={valid_lowercase}");
    println!("hex-short-supported={valid_short_encoding}");
    println!("hex-invalid-prefix={}", capture(|| ShapeEncoding::hexstring_to_bits("0x")));
    println!("hex-whitespace={}", capture(|| ShapeEncoding::hexstring_to_bits(" 8")));
    println!("hex-extra-byte-unsupported={}", capture(|| ShapeEncoding::hexstring_to_bits("8000")));
    println!("bit-empty={}", ShapeEncoding::bits_to_bitstring(&empty_bits));
    println!("bit-zero={zero_bit}");
    println!("bit-one={one_bit}");
    println!("bit-nine={nine_bits}");
    println!("bit-invalid-digit={}", capture(|| ShapeEncoding::bitstring_to_bits("102")));
    println!("bit-whitespace={}", capture(|| ShapeEncoding::bitstring_to_bits("1 0")));
    println!("decode-from-bit={}", capture(|| ShapeEncoding::decode_from(&ShapeEncodingString::Bit("10101".to_owned()))));
    println!("diff-mismatched-type={}", capture(|| ShapeEncodingString::Bit("1".to_owned()).diff(&ShapeEncodingString::Hex("8".to_owned()))));
    println!("encode-empty={}", encode(&BinaryImage::new_w_h(0, 0)));
    println!("encode-zero-width={}", encode(&BinaryImage::new_w_h(0, 3)));
    println!("encode-zero-height={}", encode(&BinaryImage::new_w_h(3, 0)));
    println!("grayscale-empty={}", encode_grayscale(&ColorImage::new_w_h(0, 0)));
    println!("grayscale-zero-width={}", encode_grayscale(&ColorImage::new_w_h(0, 3)));
    println!("grayscale-zero-height={}", encode_grayscale(&ColorImage::new_w_h(3, 0)));

    let bits = ShapeEncoding::bitstring_to_bits("10101");
    let one_pixel = ShapeEncoding::bits_to_binary_image_with_limit(&bits, 1);
    let partial = ShapeEncoding::bits_to_binary_image_with_limit(&bits, 3);
    let full = ShapeEncoding::bits_to_binary_image_with_limit(&bits, 5);
    println!("decode-limit-one={}x{}:{}", one_pixel.width, one_pixel.height, if one_pixel.get_pixel(0, 0) { '1' } else { '0' });
    println!("decode-limit-partial={}x{}:{}", partial.width, partial.height, if partial.get_pixel(0, 0) { '1' } else { '0' });
    println!("decode-limit-full={}x{}:{}", full.width, full.height, (0..full.height).map(|y| (0..full.width).map(|x| if full.get_pixel(x, y) { '1' } else { '0' }).collect::<String>()).collect::<Vec<_>>().join("/"));
    println!("decode-limit-empty={}", capture(|| ShapeEncoding::bits_to_binary_image_with_limit(&bits, 0)));
    println!("decode-limit-too-long={}", capture(|| ShapeEncoding::bits_to_binary_image_with_limit(&bits, 6)));
}
