use std::fmt::Write;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{clusters::Cluster, BinaryImage, CompoundPathElement, PathSimplifyMode, PointI32};

fn image() -> BinaryImage {
    let mut image = BinaryImage::new_w_h(15, 12);
    for y in 2..9 {
        for x in 3..12 {
            if x == 3 || x == 11 || y == 2 || y == 8 {
                image.set_pixel(x, y, true);
            }
        }
    }
    image
}

fn emit(name: &str, path: &visioncortex::CompoundPath, out: &mut String) {
    writeln!(out, "[{name}] paths={}", path.paths.len()).unwrap();
    for (index, element) in path.paths.iter().enumerate() {
        match element {
            CompoundPathElement::PathI32(value) => {
                write!(out, "path={index} i32").unwrap();
                for point in value.path.iter() { write!(out, " {},{}", point.x, point.y).unwrap(); }
                writeln!(out).unwrap();
            }
            CompoundPathElement::PathF64(value) => {
                write!(out, "path={index} f64").unwrap();
                for point in value.path.iter() {
                    write!(out, " {:016x},{:016x}", point.x.to_bits(), point.y.to_bits()).unwrap();
                }
                writeln!(out).unwrap();
            }
            CompoundPathElement::Spline(value) => {
                write!(out, "path={index} spline").unwrap();
                for point in value.points.iter() {
                    write!(out, " {:016x},{:016x}", point.x.to_bits(), point.y.to_bits()).unwrap();
                }
                writeln!(out).unwrap();
            }
        }
    }
}

fn emit_diagonal_case(name: &str, image: &BinaryImage, diagonal: bool, out: &mut String) {
    let clusters = image.to_clusters(diagonal);
    writeln!(out, "[{name}] clusters={}", clusters.len()).unwrap();
    for (index, cluster) in clusters.iter().enumerate() {
        writeln!(out, "cluster={index} size={} rect={},{},{},{}", cluster.size(), cluster.rect.left, cluster.rect.top, cluster.rect.right, cluster.rect.bottom).unwrap();
        let path = catch_unwind(AssertUnwindSafe(|| cluster.to_compound_path(PathSimplifyMode::None, 0.0, 0.0, 0, 0.0)));
        match path {
            Ok(path) => emit(&format!("{name}-{index}"), &path, out),
            Err(_) => writeln!(out, "[{name}-{index}] contour=panic").unwrap(),
        }
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let image = image();
    let cluster = image.to_clusters(false).clusters.remove(0);
    assert_eq!(cluster.rect.left, 3);
    assert_eq!(cluster.rect.top, 2);
    let mut out = String::new();
    emit("none", &cluster.to_compound_path(PathSimplifyMode::None, 0.0, 0.0, 0, 0.0), &mut out);
    emit("polygon", &cluster.to_compound_path(PathSimplifyMode::Polygon, 0.0, 0.0, 0, 0.0), &mut out);
    emit("spline", &cluster.to_compound_path(PathSimplifyMode::Spline, std::f64::consts::FRAC_PI_4, 2.0, 10, std::f64::consts::FRAC_PI_4), &mut out);

    // A one-pixel opening connects the nominal interior to the exterior. It must not
    // be emitted as a hole, and the remaining contour is intentionally pinched.
    let mut notch = BinaryImage::new_w_h(9, 9);
    for x in 1..8 { notch.set_pixel(x, 1, x != 4); notch.set_pixel(x, 7, true); }
    for y in 1..8 { notch.set_pixel(1, y, true); notch.set_pixel(7, y, true); }
    let offset = PointI32 { x: -3, y: 5 };
    emit("notch-none", &Cluster::image_to_compound_path(&offset, &notch, PathSimplifyMode::None, 0.0, 0.0, 0, 0.0), &mut out);
    emit("notch-polygon", &Cluster::image_to_compound_path(&offset, &notch, PathSimplifyMode::Polygon, 0.0, 0.0, 0, 0.0), &mut out);
    let diagonal = BinaryImage::from_string("*-\n-*");
    emit_diagonal_case("diagonal-four", &diagonal, false, &mut out);
    emit_diagonal_case("diagonal-eight", &diagonal, true, &mut out);
    let checkerboard = BinaryImage::from_string("*-*\n-*-\n*-*");
    emit_diagonal_case("checkerboard-four", &checkerboard, false, &mut out);
    emit_diagonal_case("checkerboard-eight", &checkerboard, true, &mut out);
    let mut corner_touch = BinaryImage::new_w_h(7, 7);
    for y in 1..6 {
        for x in 1..6 {
            if !(2..5).contains(&x) || !(2..5).contains(&y) { corner_touch.set_pixel(x, y, true); }
        }
    }
    corner_touch.set_pixel(1, 1, false);
    let corner_cluster = corner_touch.to_clusters(false).clusters.remove(0);
    emit("corner-touch-none", &corner_cluster.to_compound_path(PathSimplifyMode::None, 0.0, 0.0, 0, 0.0), &mut out);
    emit("corner-touch-polygon", &corner_cluster.to_compound_path(PathSimplifyMode::Polygon, 0.0, 0.0, 0, 0.0), &mut out);
    print!("{out}");
}
