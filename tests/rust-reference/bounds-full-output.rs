use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{bound, BoundingRect, BoundingRectF64, BoundStat, PointF64, PointI32};

fn rect(r: BoundingRect) -> String { format!("{},{},{},{}", r.left, r.top, r.right, r.bottom) }
fn point(p: PointI32) -> String { format!("{},{}", p.x, p.y) }
fn bits(value: f64) -> String { format!("{:016x}", value.to_bits()) }
fn capture_i32(f: impl FnOnce() -> i32) -> String {
    match catch_unwind(AssertUnwindSafe(f)) { Ok(value) => value.to_string(), Err(_) => "panic".to_owned() }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let rects = vec![
        BoundingRect::new_x_y_w_h(-2, 1, 5, 4),
        BoundingRect::new_x_y_w_h(4, 0, 3, 2),
        BoundingRect::new_x_y_w_h(4, 4, 1, 1),
        BoundingRect::new_x_y_w_h(-4, -1, 1, 1),
        BoundingRect::default(),
    ];
    for (i, r) in rects.iter().enumerate() {
        let expanded = bound::expand(*r, 1, 2);
        let squared = r.squared();
        println!("rect|{i}|{}|{}|{}|{}|{}|{}|{}", rect(*r), r.width(), r.height(), r.area(), r.is_empty(), point(r.center()), rect(expanded));
        println!("aspect|{i}|{}|{}", bits(r.aspect_ratio()), capture_i32(|| r.aspect_ratio_doubled()));
        println!("square|{i}|{}", rect(squared));
    }
    let zero_width = BoundingRect::new_x_y_w_h(1, 0, 0, 3);
    let reversed = BoundingRect::new_x_y_w_h(4, 3, -3, -2);
    println!("aspect-edge|zero-width|{}|{}", bits(zero_width.aspect_ratio()), capture_i32(|| zero_width.aspect_ratio_doubled()));
    println!("aspect-edge|reversed|{}|{}", bits(reversed.aspect_ratio()), capture_i32(|| reversed.aspect_ratio_doubled()));
    let mut relationships = Vec::new();
    for a in rects.iter() { for b in rects.iter() {
        relationships.push(format!("{}/{}/{}", a.hit(*b), a.intersect(*b), a.contains(*b)));
    }}
    println!("pairwise|{}", relationships.join(","));

    let r = rects[0];
    let boundary = r.get_boundary_points_from(PointI32::new(r.left, r.top), true)
        .iter().map(|p| point(*p)).collect::<Vec<_>>().join(";");
    println!("boundary|{boundary}");
    println!("closest|{}|{}", point(r.get_closest_point_inside(PointI32::new(r.left, r.top))), point(r.get_closest_point_outside(PointI32::new(r.left, r.top))));

    let stat = BoundStat::calculate(&rects[..4]);
    println!("stats|{},{},{},{},{}", stat.average_area, stat.average_width, stat.average_height, stat.min_width, stat.min_height);
    println!("averages|{},{}", bound::average_width(&rects[..4]), bound::average_height(&rects[..4]));
    println!("enclosing|{}|{}", rect(bound::enclosing_bound(&rects[..4])), rect(bound::enclosing_bound::<BoundingRect>(&[])));
    let groups = bound::merge_expand(rects[..4].to_vec(), 1, 1);
    let groups = groups.iter().map(|group| group.iter().map(|item| rect(*item)).collect::<Vec<_>>().join("~")).collect::<Vec<_>>().join("/");
    println!("groups|{groups}");

    let mut floating = BoundingRectF64::default();
    floating.add_point(PointF64::new(1.25, -2.5));
    floating.add_point(PointF64::new(3.1, 4.01));
    floating.merge(BoundingRectF64::new_x_y_w_h(-1.1, 0.25, 0.3, 1.0));
    println!("float|{}|{}|{}", bits(floating.left_top.x), bits(floating.left_top.y), bits(floating.right_bottom.x));
    println!("float-values|{}|{}|{}|{}|{}|{}", bits(floating.right_bottom.y), bits(floating.width()), bits(floating.height()),
        floating.to_rect().left, floating.to_rect().top, format!("{},{}", floating.to_rect().right, floating.to_rect().bottom));
    let extreme = BoundingRectF64::new(PointF64::new(f64::NEG_INFINITY, f64::NAN), PointF64::new(f64::INFINITY, f64::NAN));
    let extreme_rect = extreme.to_rect();
    println!("float-cast-edge|{}", rect(extreme_rect));

    let empty_average = catch_unwind(AssertUnwindSafe(|| bound::average_width::<BoundingRect>(&[])));
    println!("empty-average|{}", if empty_average.is_err() { "panic" } else { "returned" });
    let bad_closest = catch_unwind(AssertUnwindSafe(|| r.get_closest_point_inside(PointI32::new(0, 0))));
    println!("invalid-closest|{}", if bad_closest.is_err() { "panic" } else { "returned" });
}
