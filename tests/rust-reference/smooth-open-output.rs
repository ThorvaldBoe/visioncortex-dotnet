use std::fmt::Write;
use visioncortex::{PathF64, PointF64, SubdivideSmooth};

fn bits(points: &[PointF64]) -> String {
    points.iter().map(|p| format!(" {:016x},{:016x}", p.x.to_bits(), p.y.to_bits())).collect()
}
fn flags(values: &[bool]) -> String { values.iter().map(|v| if *v { '1' } else { '0' }).collect() }

fn main() {
    let path = PathF64::from_points(vec![
        PointF64::new(0.0, 0.0), PointF64::new(10.0, 0.0), PointF64::new(10.0, 10.0),
    ]);
    let corners = SubdivideSmooth::find_corners(&path, 1.0, false);
    let splices = SubdivideSmooth::find_splice_points(&path, 1.0, false);
    let smoothable = vec![false; path.path.len()];
    let (subdivided, output_corners, done) = SubdivideSmooth::subdivide_keep_corners(&path, &smoothable, 8.0, 1.0, false);
    let mut out = String::new();
    writeln!(out, "corners={}", flags(&corners)).unwrap();
    writeln!(out, "splices={}", flags(&splices)).unwrap();
    writeln!(out, "done={done} output-corners={}", flags(&output_corners)).unwrap();
    writeln!(out, "subdivided={}{}", subdivided.path.len(), bits(&subdivided.path)).unwrap();
    print!("{out}");
}
