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
}
