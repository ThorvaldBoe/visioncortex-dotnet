use std::fmt::Write;

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct PointI32 { pub x: i32, pub y: i32 }
impl PointI32 { pub fn new(x: i32, y: i32) -> Self { Self { x, y } } }
#[derive(Clone, Debug, Default, PartialEq, Eq)]
pub struct PathI32 { pub path: Vec<PointI32> }
impl PathI32 { pub fn new() -> Self { Self::default() } pub fn add(&mut self, point: PointI32) { self.path.push(point); } }

mod path {
    pub mod util {
        use crate::PointI32;
        pub fn signed_area(a: PointI32, b: PointI32, c: PointI32) -> i32 {
            (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x)
        }
    }
    pub mod simplify { include!(r#"__PINNED_SIMPLIFY__"#); }
}

struct Lcg(u64);
impl Lcg {
    fn next(&mut self) -> u64 {
        self.0 = self.0.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
        self.0
    }
}

fn coordinate(state: &mut Lcg, case: usize, index: usize) -> i32 {
    let value = state.next();
    match (case + index) % 5 {
        0 => (value % 201) as i32 - 100,
        1 => (value % 60001) as i32 - 30000,
        2 => [i32::MIN, i32::MIN + 1, -1, 0, 1, i32::MAX - 1, i32::MAX][value as usize % 7],
        _ => value as u32 as i32,
    }
}

fn points_text(path: &PathI32) -> String {
    path.path.iter().map(|point| format!("{},{}", point.x, point.y)).collect::<Vec<_>>().join(";")
}

fn capture(operation: impl FnOnce() -> PathI32) -> String {
    match std::panic::catch_unwind(std::panic::AssertUnwindSafe(operation)) {
        Ok(path) => format!("ok:{}", points_text(&path)),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut state = Lcg(0x51A7_5EED_0D15_CA11);
    let mut output = String::new();
    for case in 0..256 {
        let length = 3 + (state.next() % 20) as usize;
        let points = (0..length).map(|index| PointI32::new(
            coordinate(&mut state, case, index), coordinate(&mut state, case, index + 1),
        )).collect::<Vec<_>>();
        let path = PathI32 { path: points };
        let input = points_text(&path);
        let clockwise = capture(|| path::simplify::PathSimplify::remove_staircase(&path, true));
        let counter_clockwise = capture(|| path::simplify::PathSimplify::remove_staircase(&path, false));
        let penalties = capture(|| path::simplify::PathSimplify::limit_penalties(&path));
        writeln!(output, "case={case:03}|input={input}|stair-cw={clockwise}|stair-ccw={counter_clockwise}|penalties={penalties}").unwrap();
    }
    print!("{output}");
}
