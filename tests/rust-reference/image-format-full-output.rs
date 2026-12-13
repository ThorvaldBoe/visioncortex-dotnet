use visioncortex::{BinaryImage, Color, ColorImage};
use std::cell::{Cell, RefCell};

fn main() {
    let colors = [
        Color::new_rgba(1, 2, 3, 4),
        Color::new_rgba(10, 20, 30, 40),
        Color::new_rgba(11, 0, 0, 255),
        Color::new_rgba(12, 1, 2, 0),
        Color::new_rgba(200, 150, 100, 7),
        Color::new_rgba(0, 0, 0, 255),
    ];
    let mut color_image = ColorImage::new_w_h(3, 2);
    for (i, color) in colors.iter().enumerate() {
        color_image.set_pixel_at(i, color);
    }

    let visited = RefCell::new(Vec::new());
    let binary = color_image.to_binary_image(|color| {
        visited.borrow_mut().push((color.r, color.g, color.b, color.a));
        color.r > 10 && color.a < 200
    });
    assert_eq!(*visited.borrow(), colors.iter().map(|c| (c.r, c.g, c.b, c.a)).collect::<Vec<_>>());
    assert_eq!(binary.to_string(), "---\n**-\n");
    assert_eq!(binary.pixels.to_bytes(), vec![0x18]);

    let round_trip = BinaryImage::from_string("*-*\n-**\n").to_color_image();
    assert_eq!(round_trip.pixels, vec![0,0,0,255, 255,255,255,255, 0,0,0,255,
                                      255,255,255,255, 0,0,0,255, 0,0,0,255]);
    println!("color-to-binary rows=---/**- packed=[18] visited=1,2,3,4;10,20,30,40;11,0,0,255;12,1,2,0;200,150,100,7;0,0,0,255");
    println!("binary-to-color rgba=0,0,0,255;255,255,255,255;0,0,0,255;255,255,255,255;0,0,0,255;0,0,0,255");

    let native_empty = BinaryImage::new_w_h(usize::MAX, 0).to_color_image();
    println!("native-empty-binary-to-color={}x{};rgba={}", native_empty.width, native_empty.height,
        native_empty.pixels.iter().map(u8::to_string).collect::<Vec<_>>().join(","));
    let native_rotated = BinaryImage::new_w_h(usize::MAX, 0).rotate(0.0);
    println!("native-empty-binary-rotate={}x{};pixels={}", native_rotated.width, native_rotated.height, native_rotated.pixels.to_bytes().len());
    let native_visits = Cell::new(0usize);
    let native_binary = ColorImage::new_w_h(usize::MAX, 0).to_binary_image(|_| { native_visits.set(native_visits.get() + 1); false });
    println!("native-empty-color-to-binary={}x{};packed-bytes={};visits={}", native_binary.width, native_binary.height, native_binary.pixels.to_bytes().len(), native_visits.get());

    for case in 0..64 {
        let width = case % 17;
        let height = case * 5 % 13;
        let mut image = ColorImage::new_w_h(width, height);
        for y in 0..height { for x in 0..width {
            image.set_pixel(x, y, &Color::new_rgba(
                ((x * 17 + y * 7 + case * 3) % 256) as u8,
                ((x * 11 + y * 19 + case * 5) % 256) as u8,
                ((x * 23 + y * 3 + case * 13) % 256) as u8,
                ((x * 29 + y * 31 + case * 9) % 256) as u8));
        }}
        let visits = Cell::new(0usize);
        let binary = image.to_binary_image(|color| {
            let result = (color.r as usize + color.a as usize + visits.get()) % 3 == 0;
            visits.set(visits.get() + 1);
            result
        });
        let round_trip = binary.to_color_image();
        println!("seeded|{case}|{width}x{height}|rgba={}|mask-bytes={}|mask={}|round-trip={}",
            image.pixels.iter().map(|byte| format!("{byte:02x}")).collect::<String>(),
            binary.pixels.to_bytes().iter().map(|byte| format!("{byte:02x}")).collect::<String>(),
            binary.to_string().replace('\n', "/").trim_end_matches('/'),
            round_trip.pixels.iter().map(|byte| format!("{byte:02x}")).collect::<String>());
    }
}
