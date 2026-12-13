use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, PointI32};

fn capture(source: &BinaryImage) -> String {
    let mut destination = BinaryImage::new_w_h(1, 1);
    let result = catch_unwind(AssertUnwindSafe(|| destination.paste_from(source, PointI32::new(-1, 0))));
    let outcome = if result.is_ok() { "ok" } else { "panic" };
    format!("{outcome}:{}", destination.to_string().replace('\n', "/").trim_end_matches('/'))
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    println!("pixel-at-one={}", capture(&BinaryImage::from_string("-*")));
    println!("pixel-at-zero={}", capture(&BinaryImage::from_string("*-")));
    println!("empty-source={}", capture(&BinaryImage::from_string("--")));
}
