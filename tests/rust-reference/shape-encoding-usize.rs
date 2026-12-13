use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::ShapeEncoding;

fn capture<T: std::fmt::Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let max = usize::MAX;
    let above_i32 = 1usize << 32;
    let rows = [
        format!("pow2-max={}", ShapeEncoding::pow_of_two(max)),
        format!("pow4-max={}", ShapeEncoding::pow_of_four(max)),
        format!("is-pow4-max={}", ShapeEncoding::is_pow_of_four(max)),
        format!("next-pow4-max={}", ShapeEncoding::next_pow_of_four(max)),
        format!("layer-max={}", ShapeEncoding::layer_from_area(max)),
        format!("length-area-max={}", capture(|| ShapeEncoding::length_from_area(max))),
        format!("length-size-max={}", capture(|| ShapeEncoding::length_from_size(max))),
        format!("area-length-max={}", capture(|| ShapeEncoding::area_from_length(max))),
        format!("size-length-max={}", capture(|| ShapeEncoding::size_from_length(max))),
        format!("num-layers-max={}", capture(|| ShapeEncoding::num_layers(max))),
        format!("length-area-2pow32={}", capture(|| ShapeEncoding::length_from_area(above_i32))),
        format!("length-size-2pow32={}", capture(|| ShapeEncoding::length_from_size(above_i32))),
        format!("hex-bit-length-max={}", capture(|| ShapeEncoding::hexstring_to_bits_length(max))),
        format!("layer-shift-max={}", capture(|| ShapeEncoding::layer_shift(max))),
    ];
    let empty = ShapeEncoding::bitstring_to_bits("");
    let mut rows = rows.to_vec();
    for layer in 0..=8 {
        rows.push(format!("diff-layer-{layer}={}", ShapeEncoding::shape_encoding_diff_layer(&empty, &empty, layer)));
    }
    rows.push(format!("diff-layer-9={}", capture(|| ShapeEncoding::shape_encoding_diff_layer(&empty, &empty, 9))));
    println!("{}", rows.join("\n"));
}
