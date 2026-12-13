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

    let structured = [
        ("nested-ring", "*********\n*-------*\n*-*****-*\n*-*---*-*\n*-*---*-*\n*-*---*-*\n*-*****-*\n*-------*\n*********\n"),
        ("checkerboard", "*-*-*-*-*\n-*-*-*-*-\n*-*-*-*-*\n-*-*-*-*-\n*-*-*-*-*\n-*-*-*-*-\n*-*-*-*-*\n-*-*-*-*-\n"),
        ("narrow-bridges", "-----------\n---*****---\n---*---*---\n***********\n---*---*---\n---*****---\n-----------\n"),
        ("edge-touching-stairs", "*****------\n-****------\n--***------\n---**-*****\n----*-*---*\n------*****\n-----------\n"),
    ];
    for (name, source) in structured {
        let image = BinaryImage::from_string(source);
        println!("structured={name}\n{image}");
        for depth in [0usize, 1, 2, 4, i32::MAX as usize] {
            println!("structured={name} depth={depth}\n{}", Shape::erode_interior(&image, depth));
        }
    }

    let mut large_filled = BinaryImage::new_w_h(129, 97);
    for y in 0..97 { for x in 0..129 { large_filled.set_pixel(x, y, true); } }
    println!("large-filled=129x97\n{large_filled}");
    for depth in [1usize, 8, 40, i32::MAX as usize] {
        println!("large-filled depth={depth}\n{}", Shape::erode_interior(&large_filled, depth));
    }

    for (width, height) in [(0, 0), (0, 5), (6, 0), (1, 1), (1, 9), (9, 1), (2, 13), (13, 2), (3, 3), (4, 7), (7, 4), (17, 11), (41, 5), (5, 41)] {
        let mut generated = BinaryImage::new_w_h(width, height);
        let mut state = 0xC0FF_EE11u32 ^ width as u32 ^ ((height as u32) << 16);
        for y in 0..height {
            for x in 0..width {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                generated.set_pixel(x, y, state & 3 != 0);
            }
        }
        println!("generated={width}x{height}\n{generated}");
        for depth in [0usize, 1, 2, width.max(height), width + height + 1, i32::MAX as usize] {
            println!("generated={width}x{height} depth={depth}\n{}", Shape::erode_interior(&generated, depth));
        }
    }
}
