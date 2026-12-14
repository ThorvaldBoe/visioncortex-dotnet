use std::fmt::Write;
use visioncortex::polypartition::{
    triangulate_ec_vec, triangulate_mono_vec, triangulate_opt_vec, Orientation, Polygon,
    PolygonInterface,
};
use visioncortex::PointF64;

struct Lcg(u64);
impl Lcg {
    fn new(seed: u64) -> Self { Self(seed ^ 0x9E37_79B9_7F4A_7C15) }
    fn next_u64(&mut self) -> u64 {
        self.0 = self.0.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
        self.0
    }
    fn f64(&mut self) -> f64 { (self.next_u64() >> 11) as f64 / (1u64 << 53) as f64 }
    fn range(&mut self, lo: usize, hi: usize) -> usize { lo + self.next_u64() as usize % (hi - lo) }
}

fn random_simple_polygon(rng: &mut Lcg) -> Polygon {
    let n = rng.range(3, 13);
    let points = (0..n).map(|k| {
        let base = k as f64 * std::f64::consts::TAU / n as f64;
        let angle = base + (rng.f64() - 0.5) * (std::f64::consts::TAU / n as f64) * 0.8;
        let radius = 40.0 + rng.f64() * 100.0;
        PointF64::new(160.0 + radius * angle.cos(), 160.0 + radius * angle.sin())
    }).collect();
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    polygon
}

fn emit_polygon(name: &str, polygon: &Polygon, output: &mut String) {
    write!(output, "{name} n={}", polygon.num_points()).unwrap();
    for index in 0..polygon.num_points() {
        let p = polygon.get_point(index);
        write!(output, " {:016x},{:016x}", p.x.to_bits(), p.y.to_bits()).unwrap();
    }
    output.push('\n');
}

fn emit_group(name: &str, polygons: &[Polygon], output: &mut String) {
    writeln!(output, "[{name}] count={}", polygons.len()).unwrap();
    for (index, polygon) in polygons.iter().enumerate() {
        emit_polygon(&format!("poly={index}"), polygon, output);
    }
}

fn emit_outcome<E: std::fmt::Debug>(name: &str, result: Result<Vec<Polygon>, E>, output: &mut String) {
    match result {
        Ok(polygons) => emit_group(name, &polygons, output),
        Err(error) => writeln!(output, "[{name}] error={error:?}").unwrap(),
    }
}

fn main() {
    let mut rng = Lcg::new(0xC0FFEE);
    let mut output = String::new();
    for iteration in 0..500 {
        let polygon = random_simple_polygon(&mut rng);
        writeln!(output, "[iter={iteration:02}]").unwrap();
        emit_polygon("input", &polygon, &mut output);
        emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
        emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
        emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);
    }

    let half = 32i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half { points.push(PointF64::new(x as f64, (height - x * x) as f64)); }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[high-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_group("ear", &triangulate_ec_vec(vec![polygon.clone()]).unwrap(), &mut output);
    emit_group("monotone", &triangulate_mono_vec(vec![polygon.clone()]).unwrap(), &mut output);
    emit_group("optimal", &triangulate_opt_vec(vec![polygon]).unwrap(), &mut output);

    let half = 64i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half { points.push(PointF64::new(x as f64, (height - x * x) as f64)); }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[higher-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_group("ear", &triangulate_ec_vec(vec![polygon.clone()]).unwrap(), &mut output);
    emit_group("monotone", &triangulate_mono_vec(vec![polygon.clone()]).unwrap(), &mut output);
    emit_group("optimal", &triangulate_opt_vec(vec![polygon]).unwrap(), &mut output);

    let half = 128i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half { points.push(PointF64::new(x as f64, (height - x * x) as f64)); }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[large-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_group("ear", &triangulate_ec_vec(vec![polygon.clone()]).unwrap(), &mut output);
    emit_group("monotone", &triangulate_mono_vec(vec![polygon.clone()]).unwrap(), &mut output);
    emit_group("optimal", &triangulate_opt_vec(vec![polygon]).unwrap(), &mut output);

    let half = 322i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half { points.push(PointF64::new(x as f64, (height - x * x) as f64)); }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[above-643-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
    if !cfg!(debug_assertions) {
        emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);
    }

    let half = 322i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half {
        points.push(PointF64::new(x as f64, (height - x * x) as f64));
        if x == 0 { points.push(PointF64::new(0.5, height as f64 - 0.25)); }
    }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[above-1290-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
    if !cfg!(debug_assertions) {
        emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);
    }

    let half = 384i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half { points.push(PointF64::new(x as f64, (height - x * x) as f64)); }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[large-1538-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
    if !cfg!(debug_assertions) {
        emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);
    }

    let half = 512i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half { points.push(PointF64::new(x as f64, (height - x * x) as f64)); }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[large-2050-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
    if !cfg!(debug_assertions) {
        emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);
    }

    let half = 160i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half { points.push(PointF64::new(x as f64, (height - x * x) as f64)); }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[largest-vertex-count] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);

    let half = 160i32;
    let height = half * half + 1;
    let mut points = Vec::new();
    for x in -half..=half {
        points.push(PointF64::new(x as f64, (height - x * x) as f64));
        if x == 0 { points.push(PointF64::new(0.5, height as f64 - 0.25)); }
    }
    for x in (-half..=half).rev() { points.push(PointF64::new(x as f64, (x * x - height) as f64)); }
    let mut polygon = Polygon::from_points_and_is_hole(points, false);
    polygon.props_mut().set_orientation(Orientation::CounterClockwise);
    writeln!(output, "[above-allocation-probe] n={}", polygon.num_points()).unwrap();
    emit_polygon("input", &polygon, &mut output);
    emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
    emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);

    let repeated_cases = [
        ("closing-repeated", vec![
            PointF64::new(0.0, 0.0), PointF64::new(4.0, 0.0),
            PointF64::new(4.0, 4.0), PointF64::new(0.0, 4.0),
            PointF64::new(4.0, 0.0),
        ]),
        ("interior-touch", vec![
            PointF64::new(0.0, 0.0), PointF64::new(6.0, 0.0),
            PointF64::new(6.0, 6.0), PointF64::new(3.0, 3.0),
            PointF64::new(0.0, 6.0), PointF64::new(3.0, 3.0),
        ]),
    ];
    for (name, points) in repeated_cases {
        let mut polygon = Polygon::from_points_and_is_hole(points, false);
        polygon.props_mut().set_orientation(Orientation::CounterClockwise);
        writeln!(output, "[repeated-nonadjacent-{name}]").unwrap();
        emit_polygon("input", &polygon, &mut output);
        emit_outcome("ear", triangulate_ec_vec(vec![polygon.clone()]), &mut output);
        emit_outcome("monotone", triangulate_mono_vec(vec![polygon.clone()]), &mut output);
        emit_outcome("optimal", triangulate_opt_vec(vec![polygon]), &mut output);
    }
    print!("{output}");
}
