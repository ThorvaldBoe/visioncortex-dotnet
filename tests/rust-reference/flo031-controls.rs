use visioncortex::{PathF64, PointF64, Spline, SubdivideSmooth};

fn emit(name: &str, points: &[PointF64], error: f64) {
    println!("[{name}]");
    let curves = SubdivideSmooth::fit_points_with_beziers(points, error);
    println!("curves={}", curves.len());
    for curve in curves {
        for point in curve {
            println!("{:016x} {:016x}", point.x.to_bits(), point.y.to_bits());
        }
    }
}

fn emit_single(points: &[PointF64], error: f64) {
    println!("[single]");
    for point in SubdivideSmooth::fit_points_with_bezier(points, error) {
        println!("{:016x} {:016x}", point.x.to_bits(), point.y.to_bits());
    }
}

fn main() {
    let sparse = [p(147.0, 165.0), p(149.0, 168.0), p(150.0, 329.0)];
    emit("sparse", &sparse, 10.0);

    let duplicates = [p(0.0, 0.0), p(5.0, 5.0), p(5.0, 5.0), p(10.0, 40.0)];
    emit("duplicates", &duplicates, 10.0);
    emit_single(&duplicates, 10.0);

    let mut sharp = Vec::new();
    for i in 0..=20 { sharp.push(p(i as f64 * 15.0, i as f64 * 15.0)); }
    for i in 1..=20 { sharp.push(p(300.0 + i as f64 * 15.0, 300.0 - i as f64 * 15.0)); }
    emit("sharp", &sharp, 10.0);

    let boundary: Vec<_> = (0..=100)
        .map(|i| p(i as f64, ((i * i) / 1000) as f64))
        .collect();
    emit("block-boundary", &boundary, 0.5);

    let closed = PathF64::from_points(vec![
        p(147.0, 165.0), p(149.0, 168.0), p(150.0, 329.0),
        p(147.0, 329.0), p(147.0, 165.0),
    ]);
    let spline = Spline::from_path_f64(&closed, std::f64::consts::FRAC_PI_4);
    println!("[closed-path]");
    println!("points={}", spline.len());
    for point in spline.iter() {
        println!("{:016x} {:016x}", point.x.to_bits(), point.y.to_bits());
    }
}

fn p(x: f64, y: f64) -> PointF64 { PointF64 { x, y } }
