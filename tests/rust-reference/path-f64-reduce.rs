use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{PathF64, PointF64};

fn path(points: &[(f64, f64)]) -> PathF64 {
    PathF64::from_points(points.iter().map(|&(x, y)| PointF64 { x, y }).collect())
}

fn run(name: &str, points: &[(f64, f64)], tolerance: f64) {
    let result = catch_unwind(AssertUnwindSafe(|| path(points).reduce(tolerance)));
    let output = match result {
        Ok(None) => "none".to_owned(),
        Ok(Some(reduced)) => reduced.path.iter()
            .map(|p| format!("{:016x},{:016x}", p.x.to_bits(), p.y.to_bits()))
            .collect::<Vec<_>>().join(";"),
        Err(_) => "panic".to_owned(),
    };
    println!("{name}|{output}");
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    run("fractional-noop", &[(0.25,0.5),(3.25,0.5),(3.25,2.5),(0.25,2.5),(0.25,0.5)], 0.5);
    run("fractional-redundant", &[(0.0,0.0),(0.4,0.0),(4.0,0.0),(4.0,0.4),(4.0,4.0),(0.0,4.0),(0.0,3.6),(0.0,0.0)], 1.0);
    run("fractional-half-tolerance", &[(0.0,0.0),(0.4,0.0),(4.0,0.0),(4.0,0.4),(4.0,4.0),(0.0,4.0),(0.0,3.6),(0.0,0.0)], 0.5);
    run("negative-tolerance", &[(0.0,0.0),(0.4,0.0),(4.0,0.0),(4.0,0.4),(4.0,4.0),(0.0,4.0),(0.0,3.6),(0.0,0.0)], -1.0);
    run("nan-tolerance", &[(0.0,0.0),(0.4,0.0),(4.0,0.0),(4.0,0.4),(4.0,4.0),(0.0,4.0),(0.0,3.6),(0.0,0.0)], f64::NAN);
    run("infinite-tolerance", &[(0.0,0.0),(0.4,0.0),(4.0,0.0),(4.0,0.4),(4.0,4.0),(0.0,4.0),(0.0,3.6),(0.0,0.0)], f64::INFINITY);
    run("empty-path", &[], 1.0);
    run("open-path", &[(0.0,0.0),(1.0,0.0),(1.0,1.0)], 1.0);
}
