use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::Point2;

fn capture(f: impl FnOnce() -> String) -> String {
    match catch_unwind(AssertUnwindSafe(f)) { Ok(value) => value, Err(_) => "panic".to_owned() }
}

fn point(p: Point2<i32>) -> String { format!("{},{}", p.x, p.y) }

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let lines = [
        format!("add={}", capture(|| point(Point2::new(i32::MAX, 0) + Point2::new(1, 0)))),
        format!("dot-product={}", capture(|| Point2::new(50_000, 1).dot(Point2::new(50_000, 1)).to_string())),
        format!("dot-sum={}", capture(|| Point2::new(32_768, 32_768).dot(Point2::new(32_768, 32_768)).to_string())),
        format!("rotate-negate={}", capture(|| point(Point2::new(0, i32::MIN).rotate_90deg(Point2::new(0, 0), true)))),
        format!("divide-min-by-negative-one={}", capture(|| point(Point2::new(i32::MIN, 0) / -1))),
    ];
    println!("{}", lines.join("\n"));
}
