use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::PointI32;

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn point(point: PointI32) -> String {
    format!("{},{}", point.x, point.y)
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    println!("add={}", capture(|| point(PointI32::new(i32::MAX, 0) + PointI32::new(1, 0))));
    println!("subtract={}", capture(|| point(PointI32::new(i32::MIN, 0) - PointI32::new(1, 0))));
    println!("negate={}", capture(|| point(-PointI32::new(i32::MIN, 0))));
    println!("multiply={}", capture(|| point(PointI32::new(50_000, 1) * 50_000)));
    println!("dot-product={}", capture(|| PointI32::new(50_000, 1).dot(PointI32::new(50_000, 1))));
    println!("dot-sum={}", capture(|| PointI32::new(32_768, 32_768).dot(PointI32::new(32_768, 32_768))));
    println!("length-squared={}", capture(|| PointI32::new(50_000, 1).length_squared()));
    println!("rotate-subtract={}", capture(|| point(PointI32::new(i32::MAX, 0).rotate_90deg(PointI32::new(i32::MIN, 0), true))));
    println!("rotate-negate={}", capture(|| point(PointI32::new(0, i32::MIN).rotate_90deg(PointI32::default(), true))));
}
