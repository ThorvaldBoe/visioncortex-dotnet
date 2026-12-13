use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, ShapeEncoding, ShapeEncodingString};

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut image = BinaryImage::new_w_h(257, 1);
    image.set_pixel(256, 0, true);
    let (encoding, encoder_size) = ShapeEncoding::encode_binary_image_as_shape_encoding(&image);
    let bits = encoding.bits();
    let hex = match encoding.hexstring() {
        ShapeEncodingString::Hex(value) => value,
        ShapeEncodingString::Bit(_) => unreachable!(),
    };
    let decode = catch_unwind(AssertUnwindSafe(|| {
        ShapeEncoding::decode_from(&ShapeEncodingString::Hex(hex.clone()))
    }));
    println!("input=257x1 encoder-size={encoder_size} encoded-area={} bit-length={} hex-length={}", encoding.area(), bits.len(), hex.len());
    println!("decode-over-maximum={}", if decode.is_err() { "panic" } else { "returned" });
    println!("[hex]");
    println!("{hex}");
}
