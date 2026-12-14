use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::polypartition::{
    remove_holes, triangulate_ec, triangulate_ec_vec, triangulate_mono, triangulate_mono_vec,
    triangulate_opt, triangulate_opt_vec, Polygon, PolygonInterface,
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

fn polygons_output<T: PolygonInterface>(polygons: &[T]) -> String {
    polygons.iter().map(|polygon| {
        let props = polygon.props();
        let points = props.points.iter().map(|point|
            format!("{:016x},{:016x}", point.x.to_bits(), point.y.to_bits())
        ).collect::<Vec<_>>().join(";");
        format!("{}:[{points}]", if props.is_hole { "H" } else { "S" })
    }).collect::<Vec<_>>().join("/")
}

fn detailed<T: PolygonInterface>(result: Result<Vec<T>, impl std::fmt::Display>) -> String {
    match result {
        Ok(polygons) => format!("ok:{}:{}", polygons.len(), polygons_output(&polygons)),
        Err(error) => format!("err:{error}"),
    }
}

fn run_polygon_set(name: &str, outer_points: &[(f64, f64)], hole_sets: &[&[(f64, f64)]]) {
    let outer = Polygon::from_points_and_is_hole(
        outer_points.iter().map(|&(x, y)| PointF64::new(x, y)).collect(), false,
    );
    let mut input = vec![outer];
    for hole_points in hole_sets {
        input.push(Polygon::from_points_and_is_hole(
            hole_points.iter().map(|&(x, y)| PointF64::new(x, y)).collect(), true,
        ));
    }
    print!("[{name}]|remove-holes={}", catch_unwind(AssertUnwindSafe(|| detailed(remove_holes(&input))))
        .unwrap_or_else(|_| "panic".to_string()));
    print!("|ear-all={}", catch_unwind(AssertUnwindSafe(|| detailed(triangulate_ec_vec(input.clone()))))
        .unwrap_or_else(|_| "panic".to_string()));
    print!("|monotone-all={}", catch_unwind(AssertUnwindSafe(|| detailed(triangulate_mono_vec(input.clone()))))
        .unwrap_or_else(|_| "panic".to_string()));
    print!("|optimal-all={}", catch_unwind(AssertUnwindSafe(|| detailed(triangulate_opt_vec(input))))
        .unwrap_or_else(|_| "panic".to_string()));
    println!();
}

fn run_touching_holes(name: &str, hole_sets: &[&[(f64, f64)]]) {
    run_polygon_set(name, &[(0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0)], hole_sets);
}

fn run_touching_hole(name: &str, hole_points: &[(f64, f64)]) {
    run_touching_holes(name, &[hole_points]);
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
    run_touching_hole("hole-shares-edge", &[(0.0, 3.0), (3.0, 3.0), (3.0, 7.0), (0.0, 7.0)]);
    run_touching_hole("hole-touches-vertex", &[(0.0, 0.0), (3.0, 2.0), (3.0, 5.0), (0.0, 4.0)]);
    run_touching_holes("two-holes-share-opposite-edges", &[
        &[(0.0, 3.0), (3.0, 3.0), (3.0, 7.0), (0.0, 7.0)],
        &[(7.0, 3.0), (10.0, 3.0), (10.0, 7.0), (7.0, 7.0)],
    ]);
    run_polygon_set("collinear-outer-with-hole", &[(0.0, 0.0), (5.0, 0.0), (10.0, 0.0)], &[
        &[(2.0, 1.0), (3.0, 2.0), (4.0, 1.0)],
    ]);
    run_polygon_set("bowtie-outer", &[(0.0, 0.0), (10.0, 10.0), (0.0, 10.0), (10.0, 0.0)], &[]);
    run_polygon_set("overlapping-holes", &[(0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0)], &[
        &[(2.0, 2.0), (6.0, 2.0), (6.0, 6.0), (2.0, 6.0)],
        &[(4.0, 4.0), (8.0, 4.0), (8.0, 8.0), (4.0, 8.0)],
    ]);
    run_polygon_set("coincident-holes", &[(0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0)], &[
        &[(2.0, 2.0), (6.0, 2.0), (6.0, 6.0), (2.0, 6.0)],
        &[(2.0, 2.0), (6.0, 2.0), (6.0, 6.0), (2.0, 6.0)],
    ]);
    run_polygon_set("nested-holes", &[(0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0)], &[
        &[(2.0, 2.0), (8.0, 2.0), (8.0, 8.0), (2.0, 8.0)],
        &[(4.0, 4.0), (6.0, 4.0), (6.0, 6.0), (4.0, 6.0)],
    ]);
    run_polygon_set("hole-crosses-outer-edge", &[(0.0, 0.0), (10.0, 0.0), (10.0, 10.0), (0.0, 10.0)], &[
        &[(8.0, 4.0), (12.0, 4.0), (12.0, 7.0), (8.0, 7.0)],
    ]);
    run_polygon_set("pentagram-outer", &[(5.0, 0.0), (2.0, 10.0), (10.0, 4.0), (0.0, 4.0), (8.0, 10.0)], &[]);
}
