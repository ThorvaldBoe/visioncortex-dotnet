use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{Color, ColorImage, PointF32};

fn capture(image: &ColorImage, point: PointF32) -> String {
    match catch_unwind(AssertUnwindSafe(|| image.sample_pixel_at_safe(point))) {
        Ok(None) => "none".to_owned(),
        Ok(Some(color)) => format!("rgba={},{},{},{}", color.r, color.g, color.b, color.a),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let empty_width = ColorImage::new_w_h(0, 2);
    let empty_height = ColorImage::new_w_h(2, 0);
    let empty = ColorImage::new_w_h(0, 0);
    let mut pixel = ColorImage::new_w_h(1, 1);
    pixel.set_pixel(0, 0, &Color::new_rgba(17, 51, 204, 128));

    println!("empty-width-negative={}", capture(&empty_width, PointF32::new(-1.0, 0.0)));
    println!("empty-width-negative-zero={}", capture(&empty_width, PointF32::new(-0.0, 0.0)));
    println!("empty-width-origin={}", capture(&empty_width, PointF32::new(0.0, 0.0)));
    println!("empty-height-negative={}", capture(&empty_height, PointF32::new(0.0, -1.0)));
    println!("empty-height-origin={}", capture(&empty_height, PointF32::new(0.0, 0.0)));
    println!("empty-height-x-outside={}", capture(&empty_height, PointF32::new(10.0, 0.0)));
    println!("empty-origin={}", capture(&empty, PointF32::new(0.0, 0.0)));
    println!("empty-nan={}", capture(&empty, PointF32::new(f32::NAN, 0.0)));
    println!("empty-negative-nan={}", capture(&empty, PointF32::new(-f32::NAN, 0.0)));
    println!("pixel-nan={}", capture(&pixel, PointF32::new(f32::NAN, 0.0)));
    println!("pixel-negative-nan={}", capture(&pixel, PointF32::new(-f32::NAN, 0.0)));
    println!("pixel-positive-infinity={}", capture(&pixel, PointF32::new(f32::INFINITY, 0.0)));
    println!("pixel-negative-infinity={}", capture(&pixel, PointF32::new(f32::NEG_INFINITY, 0.0)));
}
