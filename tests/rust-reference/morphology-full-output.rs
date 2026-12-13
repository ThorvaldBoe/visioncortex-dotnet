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
    for depth in [0usize, 1, 2, 3, 6, 23, i32::MAX as usize, usize::MAX] {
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

    let mut large_mixed = BinaryImage::new_w_h(257, 193);
    let mut large_state = 0x7A11_C0DEu32;
    for y in 0..193 {
        for x in 0..257 {
            large_state ^= large_state << 13;
            large_state ^= large_state >> 17;
            large_state ^= large_state << 5;
            large_mixed.set_pixel(x, y, large_state & 7 < 4);
        }
    }
    for y in 40..153 { for x in 80..177 { large_mixed.set_pixel(x, y, true); } }
    for x in 0..257 { large_mixed.set_pixel(x, 10, true); }
    println!("large-mixed=257x193\n{large_mixed}");
    for depth in [0usize, 1, 2, 8, 32, 193, i32::MAX as usize] {
        println!("large-mixed depth={depth}\n{}", Shape::erode_interior(&large_mixed, depth));
    }

    let mut larger_mixed = BinaryImage::new_w_h(513, 385);
    let mut larger_state = 0x19D3_5B7Fu32;
    for y in 0..385 {
        for x in 0..513 {
            larger_state ^= larger_state << 13;
            larger_state ^= larger_state >> 17;
            larger_state ^= larger_state << 5;
            larger_mixed.set_pixel(x, y, larger_state & 7 < 4);
        }
    }
    for y in 60..320 { for x in 100..410 { larger_mixed.set_pixel(x, y, true); } }
    for x in 0..513 { larger_mixed.set_pixel(x, 20, true); }
    println!("larger-mixed=513x385\n{larger_mixed}");
    for depth in [0usize, 1, 2, 16, 64, 192, i32::MAX as usize] {
        println!("larger-mixed depth={depth}\n{}", Shape::erode_interior(&larger_mixed, depth));
    }

    let mut megapixel_frame = BinaryImage::new_w_h(1024, 1024);
    for x in 0..1024 {
        megapixel_frame.set_pixel(x, 0, true);
        megapixel_frame.set_pixel(x, 1023, true);
    }
    for y in 0..1024 {
        megapixel_frame.set_pixel(0, y, true);
        megapixel_frame.set_pixel(1023, y, true);
    }
    println!("megapixel-frame=1024x1024\n{megapixel_frame}");
    for depth in [0usize, 1, 2, i32::MAX as usize] {
        println!("megapixel-frame depth={depth}\n{}", Shape::erode_interior(&megapixel_frame, depth));
    }

    let mut large_area_frame = BinaryImage::new_w_h(2048, 2048);
    for x in 0..2048 {
        large_area_frame.set_pixel(x, 0, true);
        large_area_frame.set_pixel(x, 2047, true);
    }
    for y in 0..2048 {
        large_area_frame.set_pixel(0, y, true);
        large_area_frame.set_pixel(2047, y, true);
    }
    println!("large-area-frame=2048x2048\n{large_area_frame}");
    for depth in [0usize, 1, 2, i32::MAX as usize] {
        println!("large-area-frame depth={depth}\n{}", Shape::erode_interior(&large_area_frame, depth));
    }

    let mut above_large_area_frame = BinaryImage::new_w_h(2049, 2049);
    for x in 0..2049 {
        above_large_area_frame.set_pixel(x, 0, true);
        above_large_area_frame.set_pixel(x, 2048, true);
    }
    for y in 0..2049 {
        above_large_area_frame.set_pixel(0, y, true);
        above_large_area_frame.set_pixel(2048, y, true);
    }
    println!("large-area-frame=2049x2049\n{above_large_area_frame}");
    for depth in [0usize, 1, 2, i32::MAX as usize] {
        println!("large-area-frame depth={depth}\n{}", Shape::erode_interior(&above_large_area_frame, depth));
    }

    let mut larger_area_frame = BinaryImage::new_w_h(2304, 2304);
    for x in 0..2304 {
        larger_area_frame.set_pixel(x, 0, true);
        larger_area_frame.set_pixel(x, 2303, true);
    }
    for y in 0..2304 {
        larger_area_frame.set_pixel(0, y, true);
        larger_area_frame.set_pixel(2303, y, true);
    }
    println!("large-area-frame=2304x2304\n{larger_area_frame}");
    for depth in [0usize, 1, 2, i32::MAX as usize] {
        println!("large-area-frame depth={depth}\n{}", Shape::erode_interior(&larger_area_frame, depth));
    }

    let mut wide_line = BinaryImage::new_w_h(65_536, 1);
    let mut wide_state = 0xA17E_5EEDu32;
    for x in 0..65_536 {
        wide_state ^= wide_state << 13;
        wide_state ^= wide_state >> 17;
        wide_state ^= wide_state << 5;
        wide_line.set_pixel(x, 0, wide_state & 3 != 0);
    }
    println!("wide-line=65536x1\n{wide_line}");
    for depth in [0usize, 1, 2, i32::MAX as usize] {
        println!("wide-line depth={depth}\n{}", Shape::erode_interior(&wide_line, depth));
    }

    for (width, height) in [(usize::MAX, 0), (0, usize::MAX)] {
        let empty = BinaryImage::new_w_h(width, height);
        println!("native-empty={width}x{height}");
        for depth in [0usize, 1, usize::MAX] {
            let eroded = Shape::erode_interior(&empty, depth);
            println!("native-empty depth={depth} dims={}x{}", eroded.width, eroded.height);
        }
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
