use visioncortex::{BinaryImage, BinaryImageSampler, BoundingRect, Color, ColorImage, GrayscaleSampler};

fn regions(size: usize, sample: impl Fn(usize, usize, usize, usize) -> usize) -> String {
    let mut values = vec![sample(0, 0, size, size)];
    let half = size / 2;
    values.push(sample(0, 0, half, half));
    for y in 0..size { for x in 0..size { values.push(sample(x, y, x + 1, y + 1)); }}
    values.iter().map(usize::to_string).collect::<Vec<_>>().join(",")
}

fn binary(name: &str, source: &str, size: usize, crop: Option<BoundingRect>) {
    let image = BinaryImage::from_string(source);
    let sampler = match crop {
        Some(rect) => BinaryImageSampler::new_with_size_crop(&image, size, rect),
        None => BinaryImageSampler::new_with_size(&image, size),
    };
    let mask = sampler.image.to_string().trim_end_matches('\n').replace('\n', "/");
    let rect = sampler.bounding_rect();
    let samples = regions(size, |l,t,r,b| sampler.sample(l,t,r,b));
    println!("{name}|{}|{},{},{},{}|{mask}|{samples}", sampler.size(),
        rect.left, rect.top, rect.right, rect.bottom);
}

fn grayscale(name: &str, values: &[u8], width: usize, height: usize, size: usize) {
    let mut image = ColorImage::new_w_h(width, height);
    for (i, value) in values.iter().enumerate() { image.set_pixel(i % width, i / width, &Color::new(*value, 0, 0)); }
    let sampler = GrayscaleSampler::new_with_size(&image, size);
    println!("{name}|{}|{}|{}", sampler.size(), values.iter().map(u8::to_string).collect::<Vec<_>>().join(","),
        regions(size, |l,t,r,b| sampler.sample(l,t,r,b)));
}

fn overlay(name: &str, source_text: &str, destination_text: &str, source_rect: BoundingRect,
           destination_rect: BoundingRect, overlay: bool) {
    let source = BinaryImage::from_string(source_text);
    let mut destination = BinaryImage::from_string(destination_text);
    BinaryImageSampler::resample_image_with_crop_to_image_overlay(
        &source, source_rect, &mut destination, destination_rect, overlay);
    let mask = destination.to_string().trim_end_matches('\n').replace('\n', "/");
    println!("{name}|{}x{}|{mask}", destination.width, destination.height);
}

fn binary_pattern(width: usize, height: usize) -> String {
    (0..height).map(|y| {
        (0..width).map(|x| if (x * 7 + y * 11) % 13 < 5 { '*' } else { '-' }).collect::<String>()
    }).collect::<Vec<_>>().join("\n")
}

fn grayscale_pattern(count: usize) -> Vec<u8> {
    (0..count).map(|i| ((i * 73 + i / 7 * 19) % 256) as u8).collect()
}

fn next(state: &mut u32) -> u32 {
    *state = state.wrapping_mul(1_664_525).wrapping_add(1_013_904_223);
    *state
}

fn main() {
    binary("binary-upscale", "*-\n-*", 4, None);
    binary("binary-nonsquare", "*-*\n--*", 5, None);
    binary("binary-crop", "*---*\n-**--\n--*-*\n", 5, Some(BoundingRect::new_x_y_w_h(1, 0, 3, 3)));
    binary("binary-wide", "*-**-*", 7, None);
    binary("binary-tall-narrow", "*\n-\n*\n-\n*", 7, None);
    grayscale("gray-nonsquare", &[0,64,128,192,255,17], 3, 2, 5);
    grayscale("gray-tall", &[255,128,0,64,192,32,220,11], 2, 4, 3);
    grayscale("gray-wide", &[0,40,80,120,160,200,240], 7, 1, 5);
    grayscale("gray-tall-narrow", &[255,210,170,130,90,50,10], 1, 7, 5);
    let wide_binary = binary_pattern(257, 3);
    let tall_binary = binary_pattern(3, 257);
    binary("binary-extreme-wide", &wide_binary, 31, None);
    binary("binary-extreme-tall", &tall_binary, 31, None);
    let gray_values = grayscale_pattern(257 * 3);
    grayscale("gray-extreme-wide", &gray_values, 257, 3, 31);
    grayscale("gray-extreme-tall", &gray_values, 3, 257, 31);
    let large_wide_binary = binary_pattern(513, 257);
    let large_tall_binary = binary_pattern(257, 513);
    binary("binary-large-wide", &large_wide_binary, 47, None);
    binary("binary-large-tall", &large_tall_binary, 47, None);
    binary("binary-large-wide-crop", &large_wide_binary, 47,
        Some(BoundingRect::new_x_y_w_h(17, 3, 237, 237)));
    let large_gray_values = grayscale_pattern(513 * 257);
    grayscale("gray-large-wide", &large_gray_values, 513, 257, 47);
    grayscale("gray-large-tall", &large_gray_values, 257, 513, 47);
    let extra_wide_binary = binary_pattern(1025, 17);
    let extra_tall_binary = binary_pattern(17, 1025);
    binary("binary-extra-wide", &extra_wide_binary, 47, None);
    binary("binary-extra-tall", &extra_tall_binary, 47, None);
    binary("binary-extra-wide-square-crop", &extra_wide_binary, 47,
        Some(BoundingRect::new_x_y_w_h(504, 0, 17, 17)));
    let extra_gray_values = grayscale_pattern(1025 * 17);
    grayscale("gray-extra-wide", &extra_gray_values, 1025, 17, 47);
    grayscale("gray-extra-tall", &extra_gray_values, 17, 1025, 47);

    let mut state = 0x71c3_9a5du32;
    for case in 0..24 {
        let width = 1 + (next(&mut state) % 17) as usize;
        let height = 1 + (next(&mut state) % 17) as usize;
        let size = 1 + (next(&mut state) % 11) as usize;
        let source = (0..height).map(|_| (0..width).map(|_| if next(&mut state) % 5 < 2 { '*' } else { '-' }).collect::<String>()).collect::<Vec<_>>().join("\n");
        let crop = if case % 3 == 0 {
            let side = 1 + (next(&mut state) % width.min(height) as u32) as usize;
            let left = (next(&mut state) % (width - side + 1) as u32) as i32;
            let top = (next(&mut state) % (height - side + 1) as u32) as i32;
            Some(BoundingRect::new_x_y_w_h(left, top, side as i32, side as i32))
        } else { None };
        binary(&format!("binary-seeded-{case:02}"), &source, size, crop);
    }

    let mut state = 0x2f86_b1e7u32;
    for case in 0..24 {
        let width = 1 + (next(&mut state) % 17) as usize;
        let height = 1 + (next(&mut state) % 17) as usize;
        let size = 1 + (next(&mut state) % 11) as usize;
        let values = (0..width * height).map(|_| next(&mut state) as u8).collect::<Vec<_>>();
        grayscale(&format!("gray-seeded-{case:02}"), &values, width, height, size);
    }

    for case in 0..12 {
        let width = 4 + case % 4;
        let height = 3 + case % 3;
        let source = (0..height).map(|y| (0..width).map(|x| if (x * 5 + y * 7 + case) % 4 < 2 { '*' } else { '-' }).collect::<String>()).collect::<Vec<_>>().join("\n");
        let destination = (0..7).map(|y| (0..8).map(|x| if (x * 3 + y * 5 + case) % 7 < 3 { '*' } else { '-' }).collect::<String>()).collect::<Vec<_>>().join("\n");
        let target_width = 3 + case % 4;
        let target_height = 2 + case % 3;
        overlay(&format!("overlay-{case:02}"), &source, &destination,
                BoundingRect::new_x_y_w_h(1, 0, (width - 1) as i32, height as i32),
                BoundingRect::new_x_y_w_h(1 + (case % 2) as i32, 1, target_width as i32, target_height as i32),
                case % 2 == 0);
    }

    let wide_to_tall_source = binary_pattern(1025, 17);
    let wide_to_tall_destination = binary_pattern(263, 517);
    overlay("overlay-extra-wide-to-tall", &wide_to_tall_source, &wide_to_tall_destination,
        BoundingRect::new_x_y_w_h(0, 0, 1025, 17),
        BoundingRect::new_x_y_w_h(3, 2, 257, 513), true);
    overlay("overlay-extra-wide-to-tall-no-overlay", &wide_to_tall_source, &wide_to_tall_destination,
        BoundingRect::new_x_y_w_h(0, 0, 1025, 17),
        BoundingRect::new_x_y_w_h(3, 2, 257, 513), false);

    let tall_to_wide_source = binary_pattern(17, 1025);
    let tall_to_wide_destination = binary_pattern(517, 263);
    overlay("overlay-extra-tall-to-wide", &tall_to_wide_source, &tall_to_wide_destination,
        BoundingRect::new_x_y_w_h(0, 0, 17, 1025),
        BoundingRect::new_x_y_w_h(2, 3, 513, 257), true);
    overlay("overlay-extra-tall-to-wide-no-overlay", &tall_to_wide_source, &tall_to_wide_destination,
        BoundingRect::new_x_y_w_h(0, 0, 17, 1025),
        BoundingRect::new_x_y_w_h(2, 3, 513, 257), false);

    let million_pixel_source = binary_pattern(1025, 1025);
    let million_pixel_destination = binary_pattern(1025, 1025);
    let full_destination_rect = BoundingRect::new_x_y_w_h(0, 0, 1025, 1025);
    overlay("overlay-million-pixel-destination", &million_pixel_source, &million_pixel_destination,
        full_destination_rect, full_destination_rect, true);
    overlay("overlay-million-pixel-destination-no-overlay", &million_pixel_source, &million_pixel_destination,
        BoundingRect::new_x_y_w_h(0, 0, 1025, 1025), BoundingRect::new_x_y_w_h(0, 0, 1025, 1025), false);

    let small_source = binary_pattern(17, 17);
    let four_million_pixel_destination = binary_pattern(2048, 2048);
    let full_large_rect = BoundingRect::new_x_y_w_h(0, 0, 2048, 2048);
    overlay("overlay-four-million-pixel-destination", &small_source, &four_million_pixel_destination,
        BoundingRect::new_x_y_w_h(0, 0, 17, 17), full_large_rect, true);
    overlay("overlay-four-million-pixel-destination-no-overlay", &small_source, &four_million_pixel_destination,
        BoundingRect::new_x_y_w_h(0, 0, 17, 17), BoundingRect::new_x_y_w_h(0, 0, 2048, 2048), false);

    let above_four_million_pixel_destination = binary_pattern(2049, 2049);
    let full_above_four_million_rect = BoundingRect::new_x_y_w_h(0, 0, 2049, 2049);
    overlay("overlay-above-four-million-pixel-destination", &small_source, &above_four_million_pixel_destination,
        BoundingRect::new_x_y_w_h(0, 0, 17, 17), full_above_four_million_rect, true);
    overlay("overlay-above-four-million-pixel-destination-no-overlay", &small_source, &above_four_million_pixel_destination,
        BoundingRect::new_x_y_w_h(0, 0, 17, 17), BoundingRect::new_x_y_w_h(0, 0, 2049, 2049), false);
}
