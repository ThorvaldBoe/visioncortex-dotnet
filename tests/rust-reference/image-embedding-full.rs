use visioncortex::{Color, ColorImage, ImageEmbedding};

fn chunks(name: &str, kind: &str, values: &[u8]) {
    let hex = values.iter().map(|value| format!("{value:02X}")).collect::<String>();
    for (index, chunk) in hex.as_bytes().chunks(1024).enumerate() {
        println!("{name}|{kind}|{index:03}|{}", std::str::from_utf8(chunk).unwrap());
    }
}

fn run(name: &str, image: ColorImage) {
    let embedding = ImageEmbedding::encode(image);
    chunks(name, "embedding", &embedding.values);
    let decoded = embedding.decode();
    let mut pixels = Vec::with_capacity(128 * 128 * 3);
    for y in 0..128 { for x in 0..128 {
        let color = decoded.get_pixel(x, y);
        pixels.extend([color.r, color.g, color.b]);
    }}
    chunks(name, "decoded-row-major", &pixels);
}

fn main() {
    let mut patterned = ColorImage::new_w_h(128, 128);
    for y in 0..128 { for x in 0..128 {
        patterned.set_pixel(x, y, &Color::new(
            ((x * 17 + y * 31) % 256) as u8,
            ((x * 7 + y * 11 + 13) % 256) as u8,
            ((x * 3 + y * 5 + 19) % 256) as u8,
        ));
    }}
    run("patterned", patterned);

    let mut sparse = ColorImage::new_w_h(128, 128);
    let red = Color::new(255, 0, 0);
    sparse.set_pixel(55, 55, &red);
    for x in 56..64 { for y in 56..64 { sparse.set_pixel(x, y, &red); }}
    run("sparse-hotspot", sparse);

    let mut noisy = ColorImage::new_w_h(128, 128);
    let mut state = 0x00C0FFEEu32;
    for y in 0..128 { for x in 0..128 {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        noisy.set_pixel(x, y, &Color::new(state as u8, (state >> 8) as u8, (state >> 16) as u8));
    }}
    run("seeded-noise", noisy);

    let mut noisy_second = ColorImage::new_w_h(128, 128);
    let mut state = 0x6D2B79F5u32;
    for y in 0..128 { for x in 0..128 {
        state ^= state << 13;
        state ^= state >> 17;
        state ^= state << 5;
        noisy_second.set_pixel(x, y, &Color::new(state as u8, (state >> 8) as u8, (state >> 16) as u8));
    }}
    run("seeded-noise-second", noisy_second);
}
