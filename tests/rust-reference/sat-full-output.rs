use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{Color, ColorImage, PointI32, SummedAreaTable};

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut image = ColorImage::new_w_h(4, 3);
    for y in 0..3 { for x in 0..4 {
        let i = y * 4 + x;
        image.set_pixel(x, y, &Color::new((i * 19 % 256) as u8, (i * 37 + 11) as u8, (i * 53 + 7) as u8));
    }}
    let sat = SummedAreaTable::from_color_image(&image);
    let table = sat.sums.iter().map(u32::to_string).collect::<Vec<_>>().join(",");
    println!("table|{}|{}|{table}", sat.width, sat.height);

    let mut points = Vec::new();
    for y in -1..=sat.height as i32 { for x in -1..=sat.width as i32 {
        points.push(sat.get_bot_right_sum(x, y).to_string());
    }}
    println!("bottom-right-grid|{}", points.join(","));

    for top in 0..sat.height { for bottom in top..sat.height { for left in 0..4 { for right in left..4 {
        let x = left; let y = top; let w = right - left + 1; let h = bottom - top + 1;
        let sum = sat.get_region_sum_x_y_w_h(x, y, w, h);
        let mean = sat.get_region_mean_x_y_w_h(x, y, w, h);
        println!("region|{x},{y},{w},{h}|{sum}|{:016x}", mean.to_bits());
    }}}}

    let reversed = catch_unwind(AssertUnwindSafe(|| sat.get_region_sum_top_left_bot_right(PointI32::new(2, 1), PointI32::new(1, 2))));
    println!("reversed-region|{}", if reversed.is_err() { "panic" } else { "returned" });
    let zero = catch_unwind(AssertUnwindSafe(|| sat.get_region_sum_x_y_w_h(0, 0, 0, 1)));
    println!("zero-width|{}", if zero.is_err() { "panic" } else { "returned" });

    let empty = SummedAreaTable::from_color_image(&ColorImage::new_w_h(0, 0));
    println!("empty|{}|{}|{}", empty.width, empty.height, empty.sums.len());

    let mut medium_image = ColorImage::new_w_h(257, 263);
    for y in 0..263 { for x in 0..257 {
        let value = ((x * 17 + y * 29 + x * y * 3) % 256) as u8;
        medium_image.set_pixel(x, y, &Color::new(value, value, value));
    }}
    let medium = SummedAreaTable::from_color_image(&medium_image);
    let medium_sums = medium.sums.iter().map(u32::to_string).collect::<Vec<_>>().join(",");
    println!("medium-table|{}|{}|{medium_sums}", medium.width, medium.height);
}
