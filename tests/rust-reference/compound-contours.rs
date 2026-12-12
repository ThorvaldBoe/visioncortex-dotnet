use std::fmt::Write;
use visioncortex::{BinaryImage, CompoundPathElement, PathSimplifyMode};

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

fn main() {
    let image = image();
    let cluster = image.to_clusters(false).clusters.remove(0);
    assert_eq!(cluster.rect.left, 3);
    assert_eq!(cluster.rect.top, 2);
    let mut out = String::new();
    emit("none", &cluster.to_compound_path(PathSimplifyMode::None, 0.0, 0.0, 0, 0.0), &mut out);
    emit("polygon", &cluster.to_compound_path(PathSimplifyMode::Polygon, 0.0, 0.0, 0, 0.0), &mut out);
    emit("spline", &cluster.to_compound_path(PathSimplifyMode::Spline, std::f64::consts::FRAC_PI_4, 2.0, 10, std::f64::consts::FRAC_PI_4), &mut out);
    print!("{out}");
}
