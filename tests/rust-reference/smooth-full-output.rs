use visioncortex::{PathF64, PointF64, SubdivideSmooth};

fn bits(points: &[PointF64]) -> String {
    points.iter().map(|p| format!(" {:016x},{:016x}", canonical_bits(p.x), canonical_bits(p.y))).collect()
}

fn canonical_bits(value: f64) -> u64 {
    let bits = value.to_bits();
    if bits & 0x7ff0_0000_0000_0000 == 0x7ff0_0000_0000_0000 && bits & 0x000f_ffff_ffff_ffff != 0 {
        0x7ff8_0000_0000_0000
    } else { bits }
}

fn flags(values: &[bool]) -> String {
    values.iter().map(|v| if *v { '1' } else { '0' }).collect()
}

fn emit(name: &str, points: &[PointF64], closed: bool, threshold: f64, outset: f64, segment: f64) {
    let path = PathF64::from_points(points.to_vec());
    let corners = SubdivideSmooth::find_corners(&path, threshold, closed);
    let splices = SubdivideSmooth::find_splice_points(&path, threshold, closed);
    println!("[{name}] corners={} splices={}", flags(&corners), flags(&splices));
    let smooth = vec![false; corners.len()];
    for (mode, mask) in [("corners", corners.as_slice()), ("smooth", smooth.as_slice())] {
        let (result, new_corners, done) = SubdivideSmooth::subdivide_keep_corners(
            &path, mask, outset, segment, closed,
        );
        println!("subdivide-{mode} done={done} corners={} points={}{}", flags(&new_corners), result.path.len(), bits(&result.path));
    }
    let curves = SubdivideSmooth::fit_points_with_beziers(points, 1.5);
    println!("fit curves={}", curves.len());
    for curve in curves {
        for point in curve { println!("{:016x} {:016x}", point.x.to_bits(), point.y.to_bits()); }
    }
}

fn main() {
    let cases = vec![
        ("open-straight", vec![p(0.0, 0.0), p(2.0, 0.0), p(4.0, 0.0), p(6.0, 0.0)], false),
        ("open-corners", vec![p(0.0, 0.0), p(3.0, 0.0), p(3.0, 3.0), p(8.0, 3.0), p(8.0, 8.0)], false),
        ("open-duplicates", vec![p(0.0, 0.0), p(0.0, 0.0), p(3.0, 0.0), p(3.0, 3.0), p(6.0, 3.0)], false),
        ("closed-square", vec![p(0.0, 0.0), p(6.0, 0.0), p(6.0, 6.0), p(0.0, 6.0), p(0.0, 0.0)], true),
        ("closed-concave", vec![p(0.0, 0.0), p(8.0, 0.0), p(8.0, 3.0), p(4.0, 3.0), p(4.0, 8.0), p(0.0, 8.0), p(0.0, 0.0)], true),
    ];
    for (name, points, closed) in cases {
        emit(&format!("{name}-low"), &points, closed, 0.6, 8.0, 1.0);
        emit(&format!("{name}-high"), &points, closed, 1.5, 4.0, 2.0);
    }

    let parameter_path = vec![p(0.0, 0.0), p(3.0, 0.0), p(3.0, 3.0), p(8.0, 3.0), p(8.0, 8.0)];
    for (name, threshold, outset, segment) in [
        ("negative", -1.0, -2.0, -1.0),
        ("zero-outset", 0.0, 0.0, 1.0),
        ("nan", f64::NAN, f64::NAN, f64::NAN),
        ("positive-infinity", f64::INFINITY, f64::INFINITY, f64::INFINITY),
        ("negative-infinity", f64::NEG_INFINITY, -1.0, 0.0),
    ] {
        emit(&format!("parameter-{name}"), &parameter_path, false, threshold, outset, segment);
    }
    let epsilon_path = vec![p(-2.0, 0.0), p(-1.0, 0.0), p(1.0, 0.0), p(0.0, 0.0)];
    emit("parameter-sub-epsilon", &epsilon_path, false, 0.6, 1e17, 1.5);
}

fn p(x: f64, y: f64) -> PointF64 { PointF64::new(x, y) }
