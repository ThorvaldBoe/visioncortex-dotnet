use std::fmt::Write;
use visioncortex::ShapeEncoding;

fn main() {
    let hex = "0123456789ABCDEF".repeat(1707);
    let hex = &hex[..27308];
    let bits = ShapeEncoding::hexstring_to_bits(hex);
    assert_eq!(bits.len(), 109225);
    let bit_string = ShapeEncoding::bits_to_bitstring(&bits);
    let image = ShapeEncoding::bits_to_binary_image(&bits);
    let mut out = String::with_capacity(180_000);
    writeln!(out, "hex-length={}", hex.len()).unwrap();
    writeln!(out, "bit-length={}", bits.len()).unwrap();
    writeln!(out, "[bits]").unwrap();
    writeln!(out, "{bit_string}").unwrap();
    writeln!(out, "[decoded-image]").unwrap();
    out.push_str(&image.to_string());
    print!("{out}");
}
