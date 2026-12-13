use visioncortex::{Point2, Polar2, ToSvgString};

fn main() {
    let integer = Point2::new(3i64, 4i64);
    let other = Point2::new(-1i64, 7i64);
    let origin = Point2::new(0i64, 0i64);
    let scaled = integer * 3;
    let divided = integer / 2;
    let clockwise = integer.rotate_90deg(origin, true);
    let counterclockwise = integer.rotate_90deg(origin, false);
    println!("integer|dot={}|length_squared={}|translate={},{}|subtract={},{}|rotate_cw={},{}|rotate_ccw={},{}|scaled={},{}|divided={},{}|zero={}",
        integer.dot(other), integer.length_squared(),
        integer.translate(other).x, integer.translate(other).y,
        (integer - other).x, (integer - other).y,
        clockwise.x, clockwise.y, counterclockwise.x, counterclockwise.y,
        scaled.x, scaled.y, divided.x, divided.y, Point2::<i64>::default().is_zero());

    let float = Point2::new(3.0f64, 4.0f64);
    let origin = Point2::new(0.0f64, 0.0f64);
    let polar = float.to_polar();
    let normalized = float.normalized();
    let rotated = float.rotate(origin, 0.0);
    let rotate_origin = float.rotate_about_origin(0.0);
    let zero_normalized = origin.get_normalized();
    let polar_point = Polar2 { a: 0.0f64, r: 2.0f64 }.to_point();
    println!("float|dot={}|length_squared={}|norm={:.12}|distance={:.12}|normalized={:.12},{:.12}|zero_normalized={},{}|polar={:.12},{:.12}|rotate_zero={:.12},{:.12}|rotate_origin_zero={:.12},{:.12}|polar_zero={},{}",
        float.dot(float), float.length_squared(), float.norm(), float.distance_to(Point2::new(0.0, 0.0)),
        normalized.x, normalized.y, zero_normalized.x, zero_normalized.y, polar.a, polar.r,
        rotated.x, rotated.y, rotate_origin.x, rotate_origin.y, polar_point.x, polar_point.y);
    let svg_i32 = Point2::new(-3i32, 4i32).to_svg_string(None);
    let svg_f64 = Point2::new(1.21786434f64, 2.98252586f64).to_svg_string(Some(2));
    println!("svg|integer={}|float={}", svg_i32, svg_f64);

    let point32 = Point2::new(3.0f32, 4.0f32);
    let polar32 = point32.to_polar();
    let normalized32 = point32.get_normalized();
    let rotated32 = point32.rotate(Point2::new(0.0f32, 0.0f32), 0.5f32);
    let polar_point32 = Polar2 { a: 0.0f32, r: 2.0f32 }.to_point();
    println!("float32|dot={}|length_squared={}|norm={:.9}|distance={:.9}|normalized={:.9},{:.9}|polar={:.9},{:.9}|rotate={:.9},{:.9}|polar_zero={},{}",
        point32.dot(point32), point32.length_squared(), point32.norm(), point32.distance_to(Point2::new(0.0, 0.0)),
        normalized32.x, normalized32.y, polar32.a, polar32.r, rotated32.x, rotated32.y, polar_point32.x, polar_point32.y);
}
