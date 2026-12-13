use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::BinaryImage;

fn capture(image: &BinaryImage) -> String {
    match catch_unwind(AssertUnwindSafe(|| image.uncrop(1, 1))) {
        Ok(result) => result.to_string().replace('\n', "/").trim_end_matches('/').to_owned(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let empty = BinaryImage::new_w_h(2, 1);
    let mut set = BinaryImage::new_w_h(2, 1);
    set.set_pixel(1, 0, true);
    println!("empty={}", capture(&empty));
    println!("set={}", capture(&set));
}
