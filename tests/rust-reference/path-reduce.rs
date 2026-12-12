use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{PathI32, PointI32};

fn path(points: &[(i32, i32)]) -> PathI32 {
    PathI32::from_points(points.iter().map(|&(x, y)| PointI32 { x, y }).collect())
}

fn run(name: &str, points: &[(i32, i32)], tolerance: f64) {
    let result = catch_unwind(AssertUnwindSafe(|| path(points).reduce(tolerance)));
    let output = match result {
        Ok(None) => "none".to_owned(),
        Ok(Some(reduced)) => reduced.path.iter()
            .map(|p| format!("{},{}", p.x, p.y))
            .collect::<Vec<_>>().join(";"),
        Err(_) => "panic".to_owned(),
    };
    println!("{name}|{output}");
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    run("reduce-noop", &[(0,0),(1,0),(1,1),(0,1),(0,0)], 0.5);
    run("reduce-empty-shape", &[(0,0),(1,0),(1,1),(0,1),(0,0)], 2.0);
    run("reduce-noop-2", &[(0,0),(1,0),(10,0),(10,9),(10,10),(0,10),(0,9),(0,0)], 0.5);
    run("reduce", &[(0,0),(1,0),(10,0),(10,9),(10,10),(0,10),(0,9),(0,0)], 1.0);
    run("reduce-shuffle", &[(0,0),(1,0),(10,0),(10,10),(9,9),(0,9),(0,10),(0,0)], 1.0);
    run("diamond-noop", &[(0,0),(1,1),(0,2),(-1,1),(0,0)], 0.5);
    run("diamond", &[(0,0),(10,10),(9,9),(0,20),(0,19),(-10,10),(-10,9),(0,0)], 2.0);
    run("triangle-noop", &[(0,0),(1,1),(0,1),(0,0)], 0.5);
    run("triangle-degenerate", &[(0,0),(10,10),(0,1),(0,0)], 2.0);
    run("empty-path", &[], 1.0);
    run("open-path", &[(0,0),(1,0),(1,1)], 1.0);
}
