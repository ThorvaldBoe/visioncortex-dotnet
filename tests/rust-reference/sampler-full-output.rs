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
}
