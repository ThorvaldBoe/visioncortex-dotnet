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
    let near_min = BoundingRect { left: i32::MIN, top: i32::MIN, right: i32::MIN + 4, bottom: i32::MIN + 6 };
    let near_max = BoundingRect { left: i32::MAX - 4, top: i32::MAX - 6, right: i32::MAX, bottom: i32::MAX };
    let min_touching = BoundingRect { left: i32::MIN + 4, top: i32::MIN, right: i32::MIN + 8, bottom: i32::MIN + 6 };
    let max_touching = BoundingRect { left: i32::MAX - 8, top: i32::MAX - 6, right: i32::MAX - 4, bottom: i32::MAX };
    println!("near-min-width={}", capture(|| near_min.width()));
    println!("near-min-height={}", capture(|| near_min.height()));
    println!("near-min-area={}", capture(|| near_min.area()));
    println!("near-min-center={}", capture(|| { let p = near_min.center(); format!("{},{}", p.x, p.y) }));
    println!("near-min-aspect={}", capture(|| format!("{:016x}", near_min.aspect_ratio().to_bits())));
    println!("near-min-closest-inside={}", capture(|| { let p = near_min.get_closest_point_inside(PointI32::new(i32::MIN, i32::MIN)); format!("{},{}", p.x, p.y) }));
    println!("near-min-closest-outside={}", capture(|| { let p = near_min.get_closest_point_outside(PointI32::new(i32::MIN, i32::MIN)); format!("{},{}", p.x, p.y) }));
    println!("near-min-touch-relations={},{},{}", near_min.hit(min_touching), near_min.intersect(min_touching), near_min.contains(min_touching));
    println!("near-max-width={}", capture(|| near_max.width()));
    println!("near-max-height={}", capture(|| near_max.height()));
    println!("near-max-area={}", capture(|| near_max.area()));
    println!("near-max-center={}", capture(|| { let p = near_max.center(); format!("{},{}", p.x, p.y) }));
    println!("near-max-aspect={}", capture(|| format!("{:016x}", near_max.aspect_ratio().to_bits())));
    println!("near-max-closest-inside={}", capture(|| { let p = near_max.get_closest_point_inside(PointI32::new(i32::MAX, i32::MAX)); format!("{},{}", p.x, p.y) }));
    println!("near-max-closest-outside={}", capture(|| { let p = near_max.get_closest_point_outside(PointI32::new(i32::MAX, i32::MAX)); format!("{},{}", p.x, p.y) }));
    println!("near-max-touch-relations={},{},{}", near_max.hit(max_touching), near_max.intersect(max_touching), near_max.contains(max_touching));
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
    let area_sum = BoundingRect::new_x_y_w_h(0, 0, 50_000, 40_000);
    println!("stat-area-sum-overflow={}", capture(|| {
        let s = BoundStat::calculate(&[area_sum, area_sum]);
        format!("{},{},{},{}", s.average_area, s.average_width, s.average_height, s.min_width)
    }));
    let tall = BoundingRect::new_x_y_w_h(0, 0, 1, 1_500_000_000);
    println!("average-height-wide={}", capture(|| bound::average_height(&[tall, tall])));
    println!("stat-height-wide={}", capture(|| {
        let s = BoundStat::calculate(&[tall, tall]);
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
    let tolerance_rect = BoundingRect::new_x_y_w_h(0, 0, 10, 10);
    let tolerance_point = PointI32::new(0, 11);
    println!("boundary-tolerance-usize-wrap-zero={}", capture(|| tolerance_rect.have_point_on_boundary(tolerance_point, 1usize << 32)));
    println!("boundary-tolerance-usize-wrap-one={}", capture(|| tolerance_rect.have_point_on_boundary(tolerance_point, (1usize << 32) + 1)));
    println!("boundary-tolerance-usize-wrap-negative={}", capture(|| tolerance_rect.have_point_on_boundary(tolerance_point, (1usize << 32) + (1usize << 31))));
    println!("boundary-or-inside-tolerance-usize-wrap-one={}", capture(|| tolerance_rect.have_point_on_boundary_or_inside(tolerance_point, (1usize << 32) + 1)));
    println!("boundary-tolerance-overflow={}", capture(|| BoundingRect { left: 0, top: i32::MIN, right: 10, bottom: i32::MIN + 10 }
        .have_point_on_boundary(PointI32::new(0, i32::MIN), 1)));
}
