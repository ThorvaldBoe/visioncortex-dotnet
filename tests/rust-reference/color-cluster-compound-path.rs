use std::fmt::Write;
use visioncortex::{
    color_clusters::{Cluster, Runner, RunnerConfig},
    Color, ColorImage, CompoundPath, CompoundPathElement, PathSimplifyMode,
};

fn emit(name: &str, path: &CompoundPath, output: &mut String) {
    writeln!(output, "[{name}] paths={}", path.paths.len()).unwrap();
    for (index, element) in path.paths.iter().enumerate() {
        match element {
            CompoundPathElement::PathI32(value) => {
                write!(output, "path={index} i32").unwrap();
                for point in value.path.iter() { write!(output, " {},{}", point.x, point.y).unwrap(); }
                writeln!(output).unwrap();
            }
            CompoundPathElement::PathF64(value) => {
                write!(output, "path={index} f64").unwrap();
                for point in value.path.iter() { write!(output, " {:016x},{:016x}", point.x.to_bits(), point.y.to_bits()).unwrap(); }
                writeln!(output).unwrap();
            }
            CompoundPathElement::Spline(value) => {
                write!(output, "path={index} spline").unwrap();
                for point in value.points.iter() { write!(output, " {:016x},{:016x}", point.x.to_bits(), point.y.to_bits()).unwrap(); }
                writeln!(output).unwrap();
            }
        }
    }
}

fn main() {
    let color = Color::new(50, 80, 120);
    let mut parent_image = ColorImage::new_w_h(10, 10);
    for y in 0..10 { for x in 0..10 { parent_image.set_pixel(x, y, &color); } }
    let clusters = Runner::new(RunnerConfig::default(), parent_image).run();
    let view = clusters.view();

    let mut cluster = Cluster::new();
    for y in 1..7 { for x in 1..8 { cluster.add((y * 10 + x) as u32, &color, x as i32, y as i32); } }
    for y in 2..6 { for x in 2..7 { cluster.holes.push((y * 10 + x) as u32); } }

    let mut output = String::new();
    for (hole, hole_name) in [(true, "with-hole"), (false, "filled") ] {
        for (mode, mode_name, corner, length, iterations, splice) in [
            (PathSimplifyMode::None, "none", 0.0, 0.0, 0, 0.0),
            (PathSimplifyMode::Polygon, "polygon", 0.0, 0.0, 0, 0.0),
            (PathSimplifyMode::Spline, "spline", std::f64::consts::FRAC_PI_4, 2.0, 10, std::f64::consts::FRAC_PI_4),
        ] {
            let path = cluster.to_compound_path(&view, hole, mode, corner, length, iterations, splice);
            emit(&format!("{hole_name}-{mode_name}"), &path, &mut output);
        }
    }

    let multi_image = ColorImage::new_w_h(20, 12);
    let multi_clusters = Runner::new(RunnerConfig::default(), multi_image).run();
    let multi_view = multi_clusters.view();
    let mut multi = Cluster::new();
    for y in 1..=6 {
        for x in 1..=6 {
            if x == 1 || x == 6 || y == 1 || y == 6 {
                multi.add((y * 20 + x) as u32, &color, x as i32, y as i32);
            }
        }
    }
    for y in 2..=5 { for x in 2..=5 { multi.holes.push((y * 20 + x) as u32); } }
    for y in 2..=4 { for x in 10..=12 { multi.add((y * 20 + x) as u32, &color, x as i32, y as i32); } }
    multi.add((9 * 20 + 17) as u32, &color, 17, 9);
    for (hole, hole_name) in [(true, "multi-with-hole"), (false, "multi-filled") ] {
        for (mode, mode_name, corner, length, iterations, splice) in [
            (PathSimplifyMode::None, "none", 0.0, 0.0, 0, 0.0),
            (PathSimplifyMode::Polygon, "polygon", 0.0, 0.0, 0, 0.0),
            (PathSimplifyMode::Spline, "spline", std::f64::consts::FRAC_PI_4, 2.0, 10, std::f64::consts::FRAC_PI_4),
        ] {
            let path = multi.to_compound_path(&multi_view, hole, mode, corner, length, iterations, splice);
            emit(&format!("{hole_name}-{mode_name}"), &path, &mut output);
        }
    }

    // Exercise the path conversion after real segmentation and hierarchy
    // processing. The red ring encloses a second background component, while
    // the blue block and isolated yellow pixel produce separate output shapes.
    let mut runner_image = ColorImage::new_w_h(16, 12);
    let background = Color::new(20, 20, 20);
    let red = Color::new(240, 40, 40);
    let blue = Color::new(40, 80, 240);
    let yellow = Color::new(240, 220, 40);
    for y in 0..12 {
        for x in 0..16 {
            let color = if (x == 1 || x == 6) && (1..=6).contains(&y)
                || (y == 1 || y == 6) && (1..=6).contains(&x) { red }
                else if (8..=10).contains(&x) && (2..=4).contains(&y) { blue }
                else if x == 13 && y == 9 { yellow }
                else { background };
            runner_image.set_pixel(x, y, &color);
        }
    }
    let runner_result = Runner::new(RunnerConfig::default(), runner_image).run();
    let runner_view = runner_result.view();
    for (index, cluster) in runner_view.iter().enumerate() {
        for (mode, mode_name, corner, length, iterations, splice) in [
            (PathSimplifyMode::None, "none", 0.0, 0.0, 0, 0.0),
            (PathSimplifyMode::Polygon, "polygon", 0.0, 0.0, 0, 0.0),
            (PathSimplifyMode::Spline, "spline", std::f64::consts::FRAC_PI_4, 2.0, 10, std::f64::consts::FRAC_PI_4),
        ] {
            let path = cluster.to_compound_path(&runner_view, true, mode, corner, length, iterations, splice);
            emit(&format!("runner-{index}-{mode_name}"), &path, &mut output);
        }
    }
    print!("{output}");
}
