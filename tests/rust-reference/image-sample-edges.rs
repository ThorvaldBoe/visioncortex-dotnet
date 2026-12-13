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

    for case in 0..64usize {
        let width = 1 + case % 9;
        let height = 1 + case * 5 % 8;
        let mut image = ColorImage::new_w_h(width, height);
        for y in 0..height { for x in 0..width {
            image.set_pixel(x, y, &Color::new_rgba(
                ((x * 13 + y * 17 + case * 3) % 256) as u8,
                ((x * 7 + y * 23 + case * 5) % 256) as u8,
                ((x * 19 + y * 11 + case * 9) % 256) as u8,
                ((x * 29 + y * 3 + case * 15) % 256) as u8));
        }}
        let mut outputs = Vec::new();
        for i in 0..8usize {
            let x = (case * 7 + i * 3) % width;
            let y = (case * 5 + i * 2) % height;
            let fx = if x + 1 == width { 0.0 } else { ((case + i) % 4) as f32 * 0.25 };
            let fy = if y + 1 == height { 0.0 } else { ((case * 3 + i) % 4) as f32 * 0.25 };
            let point = PointF32::new(x as f32 + fx, y as f32 + fy);
            let direct = image.sample_pixel_at(point);
            let safe = image.sample_pixel_at_safe(point).unwrap();
            outputs.push(format!("{:08x},{:08x}:{},{},{},{}:{},{},{},{}",
                point.x.to_bits(), point.y.to_bits(), direct.r, direct.g, direct.b, direct.a,
                safe.r, safe.g, safe.b, safe.a));
        }
        println!("sampled|{case}|{width}x{height}|rgba={}|samples={}",
            image.pixels.iter().map(|byte| format!("{byte:02x}")).collect::<String>(),
            outputs.join(";"));
    }
}
