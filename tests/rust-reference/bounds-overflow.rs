use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{bound, BoundStat, BoundingRect, PointI32};

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn rect(value: BoundingRect) -> String {
    format!("{},{},{},{}", value.left, value.top, value.right, value.bottom)
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    println!("width={}", capture(|| BoundingRect { left: i32::MIN, top: 0, right: i32::MAX, bottom: 1 }.width()));
    println!("area={}", capture(|| BoundingRect::new_x_y_w_h(0, 0, 50_000, 50_000).area()));
    println!("center={}", capture(|| {
        let p = BoundingRect { left: i32::MAX - 1, top: 0, right: i32::MAX, bottom: 1 }.center();
        format!("{},{}", p.x, p.y)
    }));
    println!("new-xywh={}", capture(|| rect(BoundingRect::new_x_y_w_h(i32::MAX, 0, 1, 1))));
    println!("add-xy={}", capture(|| {
        let mut r = BoundingRect::default();
        r.add_x_y(i32::MAX, 0);
        rect(r)
    }));
    println!("translate={}", capture(|| {
        let mut r = BoundingRect { left: i32::MAX - 1, top: 0, right: i32::MAX, bottom: 1 };
        r.translate(PointI32::new(1, 0));
        rect(r)
    }));
    println!("aspect-doubled={}", capture(|| {
        BoundingRect::new_x_y_w_h(0, 0, 1 << 30, 1).aspect_ratio_doubled()
    }));
    let wide = BoundingRect::new_x_y_w_h(0, 0, 1_500_000_000, 1);
    println!("average-width-wide={}", capture(|| bound::average_width(&[wide, wide])));
    println!("stat-wide={}", capture(|| {
        let s = BoundStat::calculate(&[wide, wide]);
        format!("{},{},{},{},{}", s.average_area, s.average_width, s.average_height, s.min_width, s.min_height)
    }));
    println!("stat-area-overflow={}", capture(|| {
        let s = BoundStat::calculate(&[BoundingRect::new_x_y_w_h(0, 0, 50_000, 50_000)]);
        format!("{},{},{}", s.average_area, s.average_width, s.average_height)
    }));
    println!("expand={}", capture(|| rect(bound::expand(
        BoundingRect::new_x_y_w_h(0, 0, 1, 1), i32::MAX, 0))));
    println!("squared-distance-product={}", capture(|| BoundingRect::new_x_y_w_h(0, 0, 1, 1)
        .sq_dist(BoundingRect::new_x_y_w_h(50_000, 0, 1, 1))));
    println!("squared-distance-sum={}", capture(|| BoundingRect::default()
        .sq_dist(BoundingRect::new_x_y_w_h(32_768, 32_768, 0, 0))));
    println!("closest-outside-max={}", capture(|| {
        let p = BoundingRect { left: 0, top: 0, right: i32::MAX, bottom: 1 }
            .get_closest_point_outside(PointI32::new(i32::MAX, 0));
        format!("{},{}", p.x, p.y)
    }));
    println!("closest-outside-min={}", capture(|| {
        let p = BoundingRect { left: i32::MIN, top: 0, right: i32::MIN + 1, bottom: 1 }
            .get_closest_point_outside(PointI32::new(i32::MIN, 0));
        format!("{},{}", p.x, p.y)
    }));
    println!("closest-inside-area-overflow={}", capture(|| {
        let p = BoundingRect::new_x_y_w_h(0, 0, 50_000, 50_000)
            .get_closest_point_inside(PointI32::new(0, 0));
        format!("{},{}", p.x, p.y)
    }));
    println!("boundary-tolerance-cast={}", capture(|| BoundingRect::new_x_y_w_h(0, 0, 10, 10)
        .have_point_on_boundary(PointI32::new(0, 0), usize::MAX)));
    println!("boundary-tolerance-overflow={}", capture(|| BoundingRect { left: 0, top: i32::MIN, right: 10, bottom: i32::MIN + 10 }
        .have_point_on_boundary(PointI32::new(0, i32::MIN), 1)));
}
