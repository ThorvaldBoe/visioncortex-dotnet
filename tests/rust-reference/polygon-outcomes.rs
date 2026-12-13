use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::polypartition::{
    remove_holes, triangulate_ec, triangulate_ec_vec, triangulate_mono, triangulate_mono_vec,
    triangulate_opt, triangulate_opt_vec, Polygon,
};
use visioncortex::PointF64;

fn status<T>(result: Result<Vec<T>, impl std::fmt::Display>) -> String {
    match result { Ok(values) => format!("ok:{}", values.len()), Err(error) => format!("err:{error}") }
}

fn run(name: &str, points: &[(f64, f64)], is_hole: bool) {
    let polygon = Polygon::from_points_and_is_hole(
        points.iter().map(|&(x, y)| PointF64::new(x, y)).collect(), is_hole,
    );
    print!("[{name}]");
    let outcomes = [
        ("ear", catch_unwind(AssertUnwindSafe(|| status(triangulate_ec(&polygon))))),
        ("monotone", catch_unwind(AssertUnwindSafe(|| status(triangulate_mono(&polygon))))),
        ("optimal", catch_unwind(AssertUnwindSafe(|| status(triangulate_opt(&polygon))))),
        ("remove-holes", catch_unwind(AssertUnwindSafe(|| status(remove_holes(std::slice::from_ref(&polygon)))))),
        ("ear-all", catch_unwind(AssertUnwindSafe(|| status(triangulate_ec_vec(vec![polygon.clone()]))))),
        ("monotone-all", catch_unwind(AssertUnwindSafe(|| status(triangulate_mono_vec(vec![polygon.clone()]))))),
        ("optimal-all", catch_unwind(AssertUnwindSafe(|| status(triangulate_opt_vec(vec![polygon]))))),
    ];
    for (operation, outcome) in outcomes {
        match outcome { Ok(value) => print!("|{operation}={value}"), Err(_) => print!("|{operation}=panic") }
    }
    println!();
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    run("empty", &[], false);
    run("single", &[(1.0, 1.0)], false);
    run("two", &[(0.0, 0.0), (1.0, 1.0)], false);
    run("collinear", &[(0.0, 0.0), (1.0, 0.0), (2.0, 0.0)], false);
    run("duplicates", &[(0.0, 0.0), (0.0, 0.0), (1.0, 0.0), (1.0, 1.0)], false);
    run("zero-area", &[(5.0, 5.0), (5.0, 5.0), (5.0, 5.0)], false);
    run("hole-only", &[(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)], true);
    run("square", &[(0.0, 0.0), (4.0, 0.0), (4.0, 3.0), (0.0, 3.0)], false);
}
