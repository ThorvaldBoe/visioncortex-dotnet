use std::fmt::Write;

#[derive(Clone, Copy)]
pub struct Point2<T> { pub x: T, pub y: T }
pub type PointF64 = Point2<f64>;
pub type PointI32 = Point2<i32>;
impl Point2<f64> { pub fn new(x: f64, y: f64) -> Self { Self { x, y } } }

mod pinned_util {
    include!(r#"__PINNED_PATH_UTIL__"#);
}

fn bits(value: f64) -> String {
    if value.is_nan() { "nan".to_owned() } else { format!("{:016x}", value.to_bits()) }
}

fn next(state: &mut u64) -> u64 {
    *state = state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
    *state
}

fn coordinate(state: &mut u64) -> f64 {
    ((next(state) % 2_000_001) as i64 - 1_000_000) as f64 / 1024.0
}

fn emit(name: &str, p1: PointF64, p2: PointF64, p3: PointF64, p4: PointF64, output: &mut String) {
    match pinned_util::find_intersection(&p1, &p2, &p3, &p4) {
        Some((point, intersection)) => writeln!(output, "{name}|some|{}|{}|{}|{}", bits(point.x), bits(point.y), bits(intersection.mua), bits(intersection.mub)).unwrap(),
        None => writeln!(output, "{name}|none").unwrap(),
    }
}

fn run() {
    let mut output = String::new();
    let mut state = 0x1A7E_5EC7_0D15_CA11u64;
    for index in 0..512 {
        let points = [
            PointF64::new(coordinate(&mut state), coordinate(&mut state)),
            PointF64::new(coordinate(&mut state), coordinate(&mut state)),
            PointF64::new(coordinate(&mut state), coordinate(&mut state)),
            PointF64::new(coordinate(&mut state), coordinate(&mut state)),
        ];
        emit(&format!("random={index:03}"), points[0], points[1], points[2], points[3], &mut output);
    }

    let cases = [
        ("cross", [PointF64::new(0.0, 0.0), PointF64::new(2.0, 0.0), PointF64::new(1.0, -1.0), PointF64::new(1.0, 1.0)]),
        ("parallel", [PointF64::new(0.0, 0.0), PointF64::new(2.0, 0.0), PointF64::new(0.0, 1.0), PointF64::new(2.0, 1.0)]),
        ("coincident", [PointF64::new(0.0, 0.0), PointF64::new(2.0, 0.0), PointF64::new(1.0, 0.0), PointF64::new(1.0, 0.0)]),
        ("epsilon-boundary", [PointF64::new(0.0, 0.0), PointF64::new(1.0, 0.0), PointF64::new(0.0, 0.0), PointF64::new(1.0, 1e-7)]),
        ("below-epsilon", [PointF64::new(0.0, 0.0), PointF64::new(1.0, 0.0), PointF64::new(0.0, 0.0), PointF64::new(1.0, 0.999e-7)]),
        ("large-finite", [PointF64::new(-1e150, 0.0), PointF64::new(1e150, 0.0), PointF64::new(0.0, -1e150), PointF64::new(0.0, 1e150)]),
        ("small-finite", [PointF64::new(-1e-150, 0.0), PointF64::new(1e-150, 0.0), PointF64::new(0.0, -1e-150), PointF64::new(0.0, 1e-150)]),
        ("signed-zero", [PointF64::new(-0.0, -0.0), PointF64::new(-0.0, -0.0), PointF64::new(0.0, 0.0), PointF64::new(0.0, 0.0)]),
    ];
    for (name, points) in cases { emit(name, points[0], points[1], points[2], points[3], &mut output); }
    print!("{output}");
}

fn main() { run(); }
