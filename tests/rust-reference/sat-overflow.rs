use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{Color, ColorImage, PointI32, SummedAreaTable};

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    println!("sat-overflow={}", capture(|| {
        let width = 16_843_010usize;
        let mut image = ColorImage::new_w_h(width, 1);
        for x in 0..width { image.set_pixel(x, 0, &Color::new(255, 255, 255)); }
        let sat = SummedAreaTable::from_color_image(&image);
        sat.get_bot_right_sum(width as i32 - 1, 0)
    }));

    let side = 4105usize;
    let mut image = ColorImage::new_w_h(side, side);
    for y in 0..side { for x in 0..side { image.set_pixel(x, y, &Color::new(255, 255, 255)); }}
    let two_dimensional = capture(|| {
        let sat = SummedAreaTable::from_color_image(&image);
        sat.get_bot_right_sum(side as i32 - 1, side as i32 - 1)
    });
    if cfg!(debug_assertions) { assert_eq!(two_dimensional, "panic"); }
    else { assert_eq!(two_dimensional, "2044079"); }
    println!("sat-overflow-2d={two_dimensional}");

    let sat = SummedAreaTable::from_color_image(&ColorImage::new_w_h(1, 1));
    println!("region-x-min={}", capture(|| sat.get_region_sum_top_left_bot_right(
        PointI32::new(i32::MIN, 0), PointI32::new(0, 0))));
    println!("region-y-min={}", capture(|| sat.get_region_sum_top_left_bot_right(
        PointI32::new(0, i32::MIN), PointI32::new(0, 0))));
    println!("region-mean-x-min={}", capture(|| sat.get_region_mean_top_left_bot_right(
        PointI32::new(i32::MIN, 0), PointI32::new(0, 0))));
    println!("region-x-max={}", capture(|| sat.get_region_sum_x_y_w_h(i32::MAX as usize, 0, 1, 1)));
    println!("region-width-zero={}", capture(|| sat.get_region_sum_x_y_w_h(0, 0, 0, 1)));
    println!("region-height-zero={}", capture(|| sat.get_region_sum_x_y_w_h(0, 0, 1, 0)));
}
