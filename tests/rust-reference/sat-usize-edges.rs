use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{Color, ColorImage, SummedAreaTable};

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn capture_f64_bits(operation: impl FnOnce() -> f64) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => format!("{:016x}", value.to_bits()),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut image = ColorImage::new_w_h(1, 1);
    image.set_pixel(0, 0, &Color::new(30, 60, 90));
    let sat = SummedAreaTable::from_color_image(&image);
    let wrap = 1usize << 32;

    println!("sum-x-cast-wrap={}", capture(|| sat.get_region_sum_x_y_w_h(wrap, 0, 1, 1)));
    println!("sum-x-i32-min-cast={}", capture(|| sat.get_region_sum_x_y_w_h(1usize << 31, 0, 1, 1)));
    println!("sum-x-i32-max-add={}", capture(|| sat.get_region_sum_x_y_w_h((1usize << 31) - 1, 0, 1, 1)));
    println!("sum-y-i32-min-cast={}", capture(|| sat.get_region_sum_x_y_w_h(0, 1usize << 31, 1, 1)));
    println!("sum-y-i32-max-add={}", capture(|| sat.get_region_sum_x_y_w_h(0, (1usize << 31) - 1, 1, 1)));
    println!("sum-width-cast-wrap={}", capture(|| sat.get_region_sum_x_y_w_h(0, 0, wrap + 1, 1)));
    println!("sum-height-cast-wrap={}", capture(|| sat.get_region_sum_x_y_w_h(0, 0, 1, wrap + 1)));
    println!("sum-max-cast={}", capture(|| sat.get_region_sum_x_y_w_h(usize::MAX, 0, 1, 1)));
    println!("sum-add-wrap={}", capture(|| sat.get_region_sum_x_y_w_h(usize::MAX, 0, 2, 1)));
    println!("sum-zero-width={}", capture(|| sat.get_region_sum_x_y_w_h(0, 0, 0, 1)));
    println!("mean-area-overflow-bits={}", capture_f64_bits(|| sat.get_region_mean_x_y_w_h(0, 0, wrap + 1, wrap + 1)));

    for (width, height) in [(usize::MAX, 0usize), (0, usize::MAX), (1usize << 32, 0), (0, 1usize << 32)] {
        let empty = ColorImage::new_w_h(width, height);
        let empty_sat = SummedAreaTable::from_color_image(&empty);
        println!("empty-sat={width}x{height}|{}x{}|sums={}", empty_sat.width, empty_sat.height, empty_sat.sums.len());
    }
}
