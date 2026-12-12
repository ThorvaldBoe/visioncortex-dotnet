use visioncortex::{BinaryImage, Color, ColorImage};
use std::cell::RefCell;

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
}
