use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{Color, ColorImage, SummedAreaTable};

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
}
