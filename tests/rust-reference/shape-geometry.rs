use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, BoundingRect, PointI32, Shape};

fn mask(image: &BinaryImage) -> String { image.to_string().replace('\n', "/").trim_end_matches('/').to_owned() }
fn points(points: &[PointI32]) -> String {
    points.iter().map(|point| format!("{},{}", point.x, point.y)).collect::<Vec<_>>().join(";")
}
fn capture(operation: impl FnOnce() -> bool) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut lines = Vec::new();
    for (name, shape) in [
        ("circle-3", Shape::circle(3, 3)),
        ("circle-5", Shape::circle(5, 5)),
        ("circle-7", Shape::circle(7, 7)),
        ("circle-wide", Shape::circle(9, 5)),
        ("ellipse-5", Shape::ellipse(5, 5)),
        ("ellipse-wide", Shape::ellipse(7, 5)),
        ("ellipse-tall", Shape::ellipse(5, 7)),
        ("ellipse-empty-width", Shape::ellipse(0, 3)),
        ("rounded-zero", Shape::rounded_rect(BoundingRect::new_x_y_w_h(0, 0, 6, 4), 0)),
        ("rounded-clamped", Shape::rounded_rect(BoundingRect::new_x_y_w_h(0, 0, 10, 10), 99)),
        ("rounded-rect", Shape::rounded_rect(BoundingRect::new_x_y_w_h(0, 0, 11, 9), 4)),
    ] { lines.push(format!("mask|{name}|{}", mask(&shape.image))); }

    for (name, shape) in [
        ("circle-i32-max-plus-one-x-zero", Shape::circle(i32::MAX as usize + 1, 0)),
        ("circle-zero-x-i32-max-plus-one", Shape::circle(0, i32::MAX as usize + 1)),
        ("ellipse-i32-max-plus-one-x-zero", Shape::ellipse(i32::MAX as usize + 1, 0)),
        ("ellipse-zero-x-i32-max-plus-one", Shape::ellipse(0, i32::MAX as usize + 1)),
    ] {
        lines.push(format!("native-empty|{name}|{}x{}", shape.image.width, shape.image.height));
    }
    for (name, width, height) in [("ellipse-max-x-zero", usize::MAX, 0), ("ellipse-zero-x-max", 0, usize::MAX)] {
        let result = std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| Shape::ellipse(width, height)));
        let outcome = result.map(|shape| format!("{}x{}", shape.image.width, shape.image.height)).unwrap_or_else(|_| "panic".to_owned());
        lines.push(format!("native-empty-outcome|{name}|{outcome}"));
    }

    for (name, image) in [
        ("empty", BinaryImage::new_w_h(0, 0)),
        ("native-empty-wide", BinaryImage::new_w_h(usize::MAX, 0)),
        ("solid", BinaryImage::from_string("***\n***\n***\n")),
        ("asymmetric", BinaryImage::from_string("*--*\n**-*\n-***\n")),
    ] {
        let (boundary, first, length) = Shape::image_boundary_and_position_length(&image);
        let first = first.map(|point| format!("{},{}", point.x, point.y)).unwrap_or_else(|| "none".to_owned());
        lines.push(format!("boundary|{name}|{first}|{length}|{}|{}|{}",
            mask(&boundary), points(&Shape::image_boundary_list(&image)),
            points(&Shape::image_boundary_list_transpose(&image, true))));
    }

    let circles = [
        ("circle-5", Shape::circle(5, 5)),
        ("circle-7", Shape::circle(7, 7)),
        ("solid-3", Shape::from(BinaryImage::from_string("***\n***\n***\n"))),
    ];
    for (name, shape) in circles {
        lines.push(format!("classify|{name}|{}|{}|{}|{}",
            shape.is_circle(), shape.is_ellipse(), shape.is_quadrilateral(), shape.is_isosceles_triangle()));
    }
    let quad = Shape::from(BinaryImage::from_string("----*----\n---***---\n--*****--\n-*******-\n*********\n*********\n*********\n-*******-\n--*****--\n---***---\n----*----\n"));
    lines.push(format!("classify|quad|{}|{}|{}|{}", quad.is_circle(), quad.is_ellipse(), quad.is_quadrilateral(), quad.is_isosceles_triangle()));
    let triangle = Shape::from(BinaryImage::from_string("--*--\n-***-\n-***-\n*****\n"));
    lines.push(format!("classify|triangle|{}|{}|{}|{}", triangle.is_circle(), triangle.is_ellipse(), triangle.is_quadrilateral(), triangle.is_isosceles_triangle()));

    for (name, width, height) in [
        ("empty-0x0", 0, 0), ("empty-0x5", 0, 5), ("empty-5x0", 5, 0),
        ("thin-1x5", 1, 5), ("thin-5x1", 5, 1), ("small-4x5", 4, 5),
        ("small-5x4", 5, 4), ("rect-5x9", 5, 9), ("rect-9x5", 9, 5),
    ] {
        let shape = Shape::from(BinaryImage::new_w_h(width, height));
        lines.push(format!("classify-edge|{name}|{}|{}|{}|{}",
            capture(|| shape.is_circle()), capture(|| shape.is_ellipse()),
            capture(|| shape.is_quadrilateral()), capture(|| shape.is_isosceles_triangle())));
    }

    println!("{}", lines.join("\n"));
}
