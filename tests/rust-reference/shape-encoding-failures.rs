use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::ShapeEncoding;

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
    let empty_bits = ShapeEncoding::bitstring_to_bits("");
    let above_maximum = "00".repeat(13655);
    println!("hex-empty={}", capture(|| ShapeEncoding::hexstring_to_bits("")));
    println!("hex-invalid-digit={}", capture(|| ShapeEncoding::hexstring_to_bits("G0")));
    println!("hex-unsupported-length={}", capture(|| ShapeEncoding::hexstring_to_bits("1234")));
    println!("hex-over-maximum={}", capture(|| ShapeEncoding::hexstring_to_bits(&above_maximum)));
    println!("hex-one-digit={valid_odd_hex}");
    println!("hex-eight-one-digit={valid_odd_eight}");
    println!("bit-empty={}", ShapeEncoding::bits_to_bitstring(&empty_bits));
    println!("bit-invalid-digit={}", capture(|| ShapeEncoding::bitstring_to_bits("102")));
}
