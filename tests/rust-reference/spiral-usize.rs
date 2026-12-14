use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::SpiralWalker;

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let profile = if cfg!(debug_assertions) { "debug" } else { "release" };
    let result = catch_unwind(AssertUnwindSafe(|| {
        let mut walker = SpiralWalker::new(usize::MAX);
        let first = walker.next();
        let second = walker.next();
        format!("area={};first={first:?};second={second:?}", usize::MAX.wrapping_mul(usize::MAX))
    })).unwrap_or_else(|_| "panic".to_owned());
    println!("{profile}={result}");
}
