use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{PathI32, PointI32, SubdivideSmooth};

fn flags(values: &[bool]) -> String {
    values.iter().map(|value| if *value { '1' } else { '0' }).collect()
}

fn capture(path: PathI32) -> String {
    match catch_unwind(AssertUnwindSafe(|| SubdivideSmooth::find_corners(&path, 1.0, false))) {
        Ok(result) => flags(&result),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let difference_overflow = PathI32::from_points(vec![
        PointI32::new(i32::MIN, 0),
        PointI32::new(i32::MAX, 0),
        PointI32::new(i32::MAX, 1),
    ]);
    let length_overflow = PathI32::from_points(vec![
        PointI32::new(0, 0),
        PointI32::new(50_000, 0),
        PointI32::new(50_000, 1),
    ]);
    println!("difference-overflow={}", capture(difference_overflow));
    println!("length-overflow={}", capture(length_overflow));
}
