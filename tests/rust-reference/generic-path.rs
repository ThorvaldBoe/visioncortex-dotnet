use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{Path, Point2};

fn points<T: std::fmt::Display>(path: &Path<Point2<T>>) -> String {
    path.iter().map(|p| format!("{},{}", p.x, p.y)).collect::<Vec<_>>().join(";")
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut values = Path::<i32>::new();
    values.add(3);
    values.add(5);
    values.add(8);
    let slice = values.path[1..].iter().map(i32::to_string).collect::<Vec<_>>().join(",");
    let pop = values.pop().unwrap();
    println!("collection|{}|{}|{}|{}|{}", values.len() + 1, values.is_empty(), values[1], slice, pop);
    println!("collection-after-pop|{}|{}", values.len(), values.iter().map(i32::to_string).collect::<Vec<_>>().join(","));

    let open = Path::from_points(vec![Point2::new(0i32, 0), Point2::new(1, 0), Point2::new(1, 1)]);
    let closed = open.to_closed();
    let mut offset = closed.to_open();
    offset.offset(&Point2::new(1, -1));
    println!("open-close|{}|{}|{}", points(&open), points(&closed), points(&closed.to_open()));
    println!("offset|{}", points(&offset));
    println!("svg-open|{}", open.to_svg_string(false, &Point2::new(1, 2), None));
    println!("svg-closed|{}", closed.to_svg_string(true, &Point2::new(0, 0), None));

    let reducible = Path::from_points(vec![
        Point2::new(0i32, 0), Point2::new(1, 0), Point2::new(10, 0), Point2::new(10, 9),
        Point2::new(10, 10), Point2::new(0, 10), Point2::new(0, 9), Point2::new(0, 0),
    ]);
    println!("reduce|{}", reducible.reduce(0.5).map(|p| points(&p)).unwrap_or_else(|| "none".to_owned()));
    let float_path = Path::from_points(vec![
        Point2::new(0.0f64, 0.0), Point2::new(1.0, 0.0), Point2::new(2.0, 0.1),
        Point2::new(3.0, 0.0), Point2::new(3.0, 3.0), Point2::new(0.0, 3.0), Point2::new(0.0, 0.0),
    ]);
    println!("reduce-f64|{}", float_path.reduce(0.2).map(|p| points(&p)).unwrap_or_else(|| "none".to_owned()));
    let empty = Path::<Point2<i32>>::new();
    println!("reduce-empty|{}", if catch_unwind(AssertUnwindSafe(|| empty.reduce(1.0))).is_err() { "panic" } else { "returned" });
    let unclosed = Path::from_points(vec![Point2::new(0i32, 0), Point2::new(2, 0), Point2::new(0, 2)]);
    println!("reduce-open|{}", if catch_unwind(AssertUnwindSafe(|| unclosed.reduce(1.0))).is_err() { "panic" } else { "returned" });
}
