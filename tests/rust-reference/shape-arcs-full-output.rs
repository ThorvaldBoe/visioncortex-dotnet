use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{approximate_circle_with_spline, circular_arc, PointI32, Spline};

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn points(spline: Spline) -> String {
    spline.points.iter().map(|point| format!("{:016x},{:016x}", point.x.to_bits(), point.y.to_bits())).collect::<Vec<_>>().join(";")
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let arcs = [
        ("east-north", PointI32::new(0, 0), PointI32::new(10, 0), PointI32::new(10, 10)),
        ("east-south", PointI32::new(0, 0), PointI32::new(10, 0), PointI32::new(10, -10)),
        ("west-north", PointI32::new(10, 0), PointI32::new(0, 0), PointI32::new(0, 10)),
        ("west-south", PointI32::new(10, 0), PointI32::new(0, 0), PointI32::new(0, -10)),
        ("north-east", PointI32::new(0, 0), PointI32::new(0, 10), PointI32::new(10, 10)),
        ("north-west", PointI32::new(0, 0), PointI32::new(0, 10), PointI32::new(-10, 10)),
        ("south-east", PointI32::new(0, 10), PointI32::new(0, 0), PointI32::new(10, 0)),
        ("south-west", PointI32::new(0, 10), PointI32::new(0, 0), PointI32::new(-10, 0)),
        ("translated", PointI32::new(-31, 27), PointI32::new(-7, 27), PointI32::new(-7, 3)),
        ("zero-radius", PointI32::new(0, 0), PointI32::new(10, 0), PointI32::new(0, 10)),
        ("non-quarter", PointI32::new(0, 0), PointI32::new(10, 0), PointI32::new(15, 2)),
        ("unsupported-diagonal", PointI32::new(0, 0), PointI32::new(10, 10), PointI32::new(20, 20)),
    ];
    println!("profile={}", if cfg!(debug_assertions) { "debug" } else { "release" });
    for (name, start, corner, end) in arcs {
        println!("arc|{name}|{}", capture(|| points(circular_arc(start, corner, end))));
    }

    for (name, left_top, diameter) in [
        ("zero", PointI32::new(0, 0), 0),
        ("one", PointI32::new(0, 0), 1),
        ("odd", PointI32::new(0, 0), 7),
        ("even", PointI32::new(10, 20), 20),
        ("negative-offset", PointI32::new(-17, -23), 11),
        ("negative-one", PointI32::new(0, 0), -1),
        ("negative-even", PointI32::new(5, -7), -8),
        ("max-coordinate", PointI32::new(i32::MAX, 0), 2),
        ("y-coordinate-overflow", PointI32::new(0, i32::MAX), 2),
        ("negative-overflow", PointI32::new(i32::MIN, 0), -2),
    ] {
        println!("circle|{name}|{}", capture(|| points(approximate_circle_with_spline(left_top, diameter))));
    }
}
