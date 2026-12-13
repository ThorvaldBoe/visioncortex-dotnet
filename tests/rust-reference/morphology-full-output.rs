use visioncortex::{BinaryImage, Shape};

fn image() -> BinaryImage {
    let mut image = BinaryImage::new_w_h(29, 23);
    let mut state = 0x51A7_2026u32;
    for y in 0..23 {
        for x in 0..29 {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            image.set_pixel(x, y, state & 7 < 4);
        }
    }

    // Add a filled rectangle, a thin connected stroke, and a disconnected block.
    for y in 3..10 { for x in 3..12 { image.set_pixel(x, y, true); } }
    for x in 17..27 { image.set_pixel(x, 4, true); }
    for y in 14..21 { for x in 20..27 { image.set_pixel(x, y, true); } }
    image
}

fn main() {
    let image = image();
    println!("input\n{}", image);
    for depth in [0usize, 1, 2, 3, 6, 23, i32::MAX as usize] {
        println!("depth={depth}\n{}", Shape::erode_interior(&image, depth));
    }
}
