use visioncortex::{BinaryImage, Color, ColorImage, SummedAreaTable};

fn main() {
    let values: [u8; 36] = [
        31, 2, 4, 33, 5, 36, 12, 26, 9, 10, 29, 25,
        13, 17, 21, 22, 20, 18, 24, 23, 15, 16, 14, 19,
        30, 8, 28, 27, 11, 7, 1, 35, 34, 3, 32, 6,
    ];
    let mut gray = ColorImage::new_w_h(6, 6);
    for (i, value) in values.iter().copied().enumerate() {
        gray.set_pixel_at(i, &Color::new(value, value, value));
    }
    let sat = SummedAreaTable::from_color_image(&gray);
    let whole_table = sat.sums.iter().map(u32::to_string).collect::<Vec<_>>().join(",");
    let queries = [(0, 0, 1, 1), (2, 3, 3, 2), (0, 0, 6, 6), (1, 2, 3, 4)];
    let regions = queries.iter().map(|&(x, y, w, h)| sat.get_region_sum_x_y_w_h(x, y, w, h).to_string()).collect::<Vec<_>>().join(",");

    let mut mask = BinaryImage::new_w_h(3, 2);
    for (x, y) in [(0, 0), (2, 0), (1, 1), (2, 1)] { mask.set_pixel(x, y, true); }
    let bits = mask.pixels.iter().map(|set| if set { '1' } else { '0' }).collect::<String>();
    println!("sat={whole_table}");
    println!("regions={regions}");
    println!("mask={bits}");
    println!("rgb={}", gray.iter().map(|c| format!("{}:{}:{}:{}", c.r, c.g, c.b, c.a)).collect::<Vec<_>>().join(","));
}
