use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{
    approximate_circle_with_spline, clusters::Cluster, reduce::simplify_radial_dist, PathI32,
    PathWalker, PointI32,
};

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn point(point: PointI32) -> String {
    format!("{},{}", point.x, point.y)
}

fn point_usize(point: visioncortex::PointUsize) -> String {
    format!("{},{}", point.x, point.y)
}

fn rect(rect: visioncortex::BoundingRect) -> String {
    format!("{},{},{},{}", rect.left, rect.top, rect.right, rect.bottom)
}

fn add_u8(left: u8, right: u8) -> u8 { left + right }
fn subtract_u8(left: u8, right: u8) -> u8 { left - right }
fn multiply_u8(left: u8, right: u8) -> u8 { left * right }
fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    println!("add={}", capture(|| point(PointI32::new(i32::MAX, 0) + PointI32::new(1, 0))));
    println!("subtract={}", capture(|| point(PointI32::new(i32::MIN, 0) - PointI32::new(1, 0))));
    println!("negate={}", capture(|| point(-PointI32::new(i32::MIN, 0))));
    println!("multiply={}", capture(|| point(PointI32::new(50_000, 1) * 50_000)));
    println!("dot-product={}", capture(|| PointI32::new(50_000, 1).dot(PointI32::new(50_000, 1))));
    println!("dot-sum={}", capture(|| PointI32::new(32_768, 32_768).dot(PointI32::new(32_768, 32_768))));
    println!("length-squared={}", capture(|| PointI32::new(50_000, 1).length_squared()));
    println!("rotate-subtract={}", capture(|| point(PointI32::new(i32::MAX, 0).rotate_90deg(PointI32::new(i32::MIN, 0), true))));
    println!("rotate-negate={}", capture(|| point(PointI32::new(0, i32::MIN).rotate_90deg(PointI32::default(), true))));
    println!("u8-add={}", capture(|| format!("{}", add_u8(u8::MAX, 1))));
    println!("u8-subtract={}", capture(|| format!("{}", subtract_u8(0, 1))));
    println!("u8-multiply={}", capture(|| format!("{}", multiply_u8(20, 20))));
    println!("u8-dot-product={}", capture(|| {
        let p = visioncortex::PointU8::new(20, 20);
        p.dot(visioncortex::PointU8::new(20, 20))
    }));
    println!("u8-dot-sum={}", capture(|| {
        let p = visioncortex::PointU8::new(15, 15);
        p.dot(p)
    }));
    println!("usize-add={}", capture(|| point_usize(visioncortex::PointUsize::new(usize::MAX, 0) + visioncortex::PointUsize::new(1, 0))));
    println!("usize-subtract={}", capture(|| point_usize(visioncortex::PointUsize::new(0, 0) - visioncortex::PointUsize::new(1, 0))));
    println!("usize-multiply={}", capture(|| point_usize(visioncortex::PointUsize::new(1usize << 32, 1) * (1usize << 32))));
    println!("usize-dot-product={}", capture(|| {
        visioncortex::PointUsize::new(1usize << 32, 1).dot(visioncortex::PointUsize::new(1usize << 32, 1))
    }));
    println!("usize-dot-sum={}", capture(|| {
        let p = visioncortex::PointUsize::new(3_037_000_500, 3_037_000_500);
        p.dot(p)
    }));
    println!("path-offset={}", capture(|| {
        let mut path = PathI32::from_points(vec![PointI32::new(i32::MAX, 0)]);
        path.offset(&PointI32::new(1, 0));
        point(path.path[0])
    }));
    println!("path-svg-offset={}", capture(|| {
        PathI32::from_points(vec![PointI32::new(i32::MAX, 0)])
            .to_svg_string(false, &PointI32::new(1, 0), None)
    }));
    println!("cluster-offset={}", capture(|| {
        let mut cluster = Cluster::default();
        cluster.add(PointI32::new(i32::MAX, 0));
        cluster.offset(PointI32::new(1, 0));
        format!("{}|{}", point(cluster.points[0]), rect(cluster.rect))
    }));
    println!("walker-ahead={}", capture(|| point(PathWalker::ahead_of(PointI32::new(i32::MAX, 0), 2))));
    println!("path-simplify-product={}", capture(|| {
        let points = [PointI32::new(0, 0), PointI32::new(50_000, 0), PointI32::new(50_000, 0)];
        simplify_radial_dist(&points, 1.0).iter().map(|p| point(*p)).collect::<Vec<_>>().join(";")
    }));
    println!("path-simplify-sum={}", capture(|| {
        let points = [PointI32::new(0, 0), PointI32::new(32_768, 32_768), PointI32::new(32_768, 32_768)];
        simplify_radial_dist(&points, 1.0).iter().map(|p| point(*p)).collect::<Vec<_>>().join(";")
    }));
    println!("circle-coordinate-overflow={}", capture(|| format!("returned:{}", approximate_circle_with_spline(PointI32::new(i32::MAX, 0), 2).points.len())));
}
