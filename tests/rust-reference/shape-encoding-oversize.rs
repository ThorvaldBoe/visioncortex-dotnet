use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, ShapeEncoding, ShapeEncodingString};

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    for width in [257, 513, 1025, 2049, 4097] {
        let mut image = BinaryImage::new_w_h(width, 1);
        image.set_pixel(width - 1, 0, true);
        let (encoding, encoder_size) = ShapeEncoding::encode_binary_image_as_shape_encoding(&image);
        let bits = encoding.bits();
        let hex = match encoding.hexstring() {
            ShapeEncodingString::Hex(value) => value,
            ShapeEncodingString::Bit(_) => unreachable!(),
        };
        let decode = catch_unwind(AssertUnwindSafe(|| {
            ShapeEncoding::decode_from(&ShapeEncodingString::Hex(hex.clone()))
        }));
        println!("input={width}x1 encoder-size={encoder_size} encoded-area={} bit-length={} hex-length={}", encoding.area(), bits.len(), hex.len());
        println!("decode-over-maximum={}", if decode.is_err() { "panic" } else { "returned" });
        println!("[hex]");
        println!("{hex}");
    }
}
