use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::ColorI32;

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn show(color: ColorI32) -> String { format!("{},{},{}", color.r, color.g, color.b) }

fn next(state: &mut u64) -> u64 {
    *state = state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
    *state
}

fn value(state: &mut u64, case: usize) -> i32 {
    let random = next(state);
    match case % 4 {
        0 => random as u32 as i32,
        1 => (random % 65536) as i32 - 32768,
        2 => [i32::MIN, i32::MIN + 1, -1, 0, 1, i32::MAX - 1, i32::MAX][(random as usize) % 7],
        _ => (random % 320) as i32,
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut state = 0x51A7_15E5_D15C_A11Eu64;
    for case in 0..1024 {
        let a = ColorI32 { r: value(&mut state, case), g: value(&mut state, case + 1), b: value(&mut state, case + 2) };
        let b = ColorI32 { r: value(&mut state, case + 3), g: value(&mut state, case + 4), b: value(&mut state, case + 5) };
        println!(
            "case={case:03}|a={}|b={}|add={}|diff={}|distance-squared={}|grayscale={}|absolute={}|to-color={}",
            show(a), show(b),
            capture(|| show(a.add(&b))),
            capture(|| show(a.diff(&b))),
            capture(|| a.distance_squared(&b)),
            capture(|| a.grayscale()),
            capture(|| a.absolute()),
            capture(|| { let color = a.to_color(); format!("{},{},{}", color.r, color.g, color.b) }),
        );
    }
}
