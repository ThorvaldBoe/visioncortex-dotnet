use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BitVec, ShapeEncoding};

fn capture<T: std::fmt::Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    for layers in [0usize, 1, 2, 31, 32, 33, 34, 64, 65, 66] {
        let encoding = ShapeEncoding { seq: vec![BitVec::new(); layers] };
        println!("layers={layers}|size={}|area={}|length={}",
            capture(|| encoding.size()),
            capture(|| encoding.area()),
            capture(|| encoding.length()));
    }
}
