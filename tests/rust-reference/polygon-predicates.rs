use visioncortex::{PointF64, polypartition};

fn encode(value: f64) -> String {
    if value.is_nan() {
        if value.is_sign_negative() { "-nan".to_owned() } else { "nan".to_owned() }
    } else if value == f64::INFINITY {
        "inf".to_owned()
    } else if value == f64::NEG_INFINITY {
        "-inf".to_owned()
    } else {
        format!("{:016x}", value.to_bits())
    }
}

fn point(x: i32, y: i32) -> PointF64 { PointF64::new(x as f64, y as f64) }

fn main() {
    let mut lines = Vec::new();
    for i in 0..256i32 {
        let p = |n: i32| point((n * 37 % 23) - 11, (n * 19 % 29) - 14);
        let a = p(i); let b = p(i + 7); let c = p(i + 13); let q = p(i + 21);
        let normalized = polypartition::normalize(&a);
        let d = polypartition::distance(&a, &b);
        let same = polypartition::point_f64_approximately(a, b);
        let line = format!("{i}|{}|{}|{}|{}|{}|{}|{}|{}|{}|{}",
            polypartition::f64_approximately(a.x, b.x), same,
            polypartition::is_convex(&a, &b, &c), polypartition::is_reflex(&a, &b, &c),
            polypartition::is_inside(&a, &b, &c, &q), polypartition::is_in_cone(&a, &b, &c, &q),
            polypartition::intersects(&a, &b, &c, &q),
            encode(normalized.x), encode(normalized.y), encode(d));
        lines.push(line);
    }

    let eps = f64::from_bits(0x3e7ad7f29abcaf48); // nearest representable value to 1e-7
    let nan = f64::NAN;
    let negative_nan = f64::from_bits(0xfff8000000000001);
    let edges = [
        (0.0, eps), (0.0, f64::from_bits(eps.to_bits() + 1)),
        (-0.0, 0.0), (f64::INFINITY, f64::INFINITY),
        (f64::NEG_INFINITY, f64::INFINITY), (nan, 0.0), (negative_nan, 0.0),
    ];
    for (index, (a, b)) in edges.into_iter().enumerate() {
        let p = PointF64::new(a, b);
        let q = PointF64::new(b, a);
        let normalized = polypartition::normalize(&p);
        lines.push(format!("edge-{index}|{}|{}|{}|{}|{}|{}",
            polypartition::f64_approximately(a, b),
            polypartition::point_f64_approximately(p, q),
            polypartition::intersects(&p, &q, &PointF64::new(1.0, 0.0), &PointF64::new(0.0, 1.0)),
            encode(normalized.x), encode(normalized.y),
            encode(polypartition::distance(&p, &q))));
    }

    let targeted = [
        ("crossing", (0, 0), (4, 4), (0, 4), (4, 0)),
        ("shared-endpoint", (0, 0), (4, 0), (4, 0), (4, 4)),
        ("collinear-overlap", (0, 0), (5, 0), (2, 0), (7, 0)),
        ("repeated-segment", (2, 2), (2, 2), (1, 1), (3, 3)),
        ("degenerate-triangle", (1, 1), (1, 1), (1, 1), (2, 2)),
    ];
    for (name, (ax, ay), (bx, by), (cx, cy), (qx, qy)) in targeted {
        let a = point(ax, ay); let b = point(bx, by); let c = point(cx, cy); let q = point(qx, qy);
        let normalized = polypartition::normalize(&a);
        lines.push(format!("target-{name}|{}|{}|{}|{}|{}|{}|{}|{}|{}|{}",
            polypartition::f64_approximately(a.x, b.x),
            polypartition::point_f64_approximately(a, b),
            polypartition::is_convex(&a, &b, &c),
            polypartition::is_reflex(&a, &b, &c),
            polypartition::is_inside(&a, &b, &c, &q),
            polypartition::is_in_cone(&a, &b, &c, &q),
            polypartition::intersects(&a, &b, &c, &q),
            encode(normalized.x), encode(normalized.y),
            encode(polypartition::distance(&a, &b))));
    }

    let scaled = [
        ("near-collinear-cross", (-1.0e6, 0.0), (1.0e6, 0.0), (0.0, -1.0e-7), (0.0, 1.0e-7)),
        ("near-collinear-parallel", (-1.0e6, 0.0), (1.0e6, 0.0), (-1.0e6, 1.0e-7), (1.0e6, 2.0e-7)),
        ("large-translated", (1.0e16, 1.0e16), (1.0e16 + 8.0, 1.0e16 + 8.0), (1.0e16, 1.0e16 + 8.0), (1.0e16 + 8.0, 1.0e16)),
        ("large-finite-products", (1.0e150, 1.0e150), (1.0e150 + 1.0e140, 1.0e150 + 1.0e140), (1.0e150, 1.0e150 + 1.0e140), (1.0e150 + 1.0e140, 1.0e150)),
        ("overflowing-products", (0.0, 0.0), (1.0e200, 1.0e200), (0.0, 1.0e200), (1.0e200, 0.0)),
    ];
    for (name, (ax, ay), (bx, by), (cx, cy), (qx, qy)) in scaled {
        let a = PointF64::new(ax, ay); let b = PointF64::new(bx, by);
        let c = PointF64::new(cx, cy); let q = PointF64::new(qx, qy);
        let normalized = polypartition::normalize(&a);
        lines.push(format!("scaled-{name}|{}|{}|{}|{}|{}|{}|{}|{}|{}|{}",
            polypartition::f64_approximately(a.x, b.x),
            polypartition::point_f64_approximately(a, b),
            polypartition::is_convex(&a, &b, &c),
            polypartition::is_reflex(&a, &b, &c),
            polypartition::is_inside(&a, &b, &c, &q),
            polypartition::is_in_cone(&a, &b, &c, &q),
            polypartition::intersects(&a, &b, &c, &q),
            encode(normalized.x), encode(normalized.y),
            encode(polypartition::distance(&a, &b))));
    }
    println!("{}", lines.join("\n"));
}
