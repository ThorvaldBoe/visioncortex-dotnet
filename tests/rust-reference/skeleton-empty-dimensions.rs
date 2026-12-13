use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::BinaryImage;

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    for (width, height) in [
        (0usize, 0usize),
        (0, 3),
        (3, 0),
        (u16::MAX as usize, 0),
        (u16::MAX as usize + 1, 0),
        (0, u16::MAX as usize),
        (0, u16::MAX as usize + 1),
    ] {
        let outcome = catch_unwind(AssertUnwindSafe(|| {
            let skeleton = BinaryImage::new_w_h(width, height).to_skeleton();
            format!("returned|{}x{}|stat={}", skeleton.image.width, skeleton.image.height, skeleton.stat.count)
        }));
        match outcome {
            Ok(value) => println!("{width}x{height}|{value}"),
            Err(_) => println!("{width}x{height}|panic"),
        }
    }
}
