use visioncortex::reduce::{reduce, simplify_douglas_peucker, simplify_radial_dist};
use visioncortex::{PointF64, PointI32};

fn i32_points(points: &[PointI32]) -> String {
    points.iter().map(|p| format!("{},{}", p.x, p.y)).collect::<Vec<_>>().join(";")
}

fn f64_points(points: &[PointF64]) -> String {
    points.iter().map(|p| format!("{:016x},{:016x}", p.x.to_bits(), p.y.to_bits())).collect::<Vec<_>>().join(";")
}

fn main() {
    let integer = [PointI32::new(0, 0), PointI32::new(1, 1), PointI32::new(2, 0),
        PointI32::new(3, 2), PointI32::new(4, 0), PointI32::new(5, 0)];
    println!("i32-radial|{}", i32_points(&simplify_radial_dist(&integer, 1.0)));
    println!("i32-douglas|{}", i32_points(&simplify_douglas_peucker(&integer, 1.0)));
    println!("i32-reduce|{}", i32_points(&reduce(&integer, 1.0)));
    println!("i32-zero-tolerance|{}", i32_points(&reduce(&integer, 0.0)));
    println!("empty-radial|{}", i32_points(&simplify_radial_dist(&[], 1.0)));
    println!("empty-reduce|{}", i32_points(&reduce(&[], 1.0)));
    let empty_douglas_panics = std::panic::catch_unwind(|| simplify_douglas_peucker::<i32>(&[], 1.0)).is_err();
    println!("empty-douglas|{}", if empty_douglas_panics { "panic" } else { "returned" });

    let floating = [PointF64::new(0.25, 0.5), PointF64::new(0.75, 0.75), PointF64::new(1.25, 0.5),
        PointF64::new(1.75, 1.5), PointF64::new(2.25, 0.5), PointF64::new(2.75, 0.5)];
    println!("f64-radial|{}", f64_points(&simplify_radial_dist(&floating, 0.25)));
    println!("f64-douglas|{}", f64_points(&simplify_douglas_peucker(&floating, 0.25)));
    println!("f64-reduce|{}", f64_points(&reduce(&floating, 0.5)));
    println!("f64-zero-tolerance|{}", f64_points(&reduce(&floating, 0.0)));
    println!("f64-negative-tolerance|{}", f64_points(&reduce(&floating, -0.5)));
    println!("f64-nan-tolerance|{}", f64_points(&reduce(&floating, f64::NAN)));
    println!("f64-infinite-tolerance|{}", f64_points(&reduce(&floating, f64::INFINITY)));
}
