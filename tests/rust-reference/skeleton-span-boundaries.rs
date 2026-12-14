use visioncortex::BinaryImage;

fn emit(name: &str, width: usize, height: usize) {
    let mut image = BinaryImage::new_w_h(width, height);
    for y in 0..height {
        for x in 0..width {
            image.set_pixel(x, y, true);
        }
    }
    let skeleton = image.to_skeleton();
    println!("[{name}] {}x{}", skeleton.image.width, skeleton.image.height);
    for y in 0..height {
        let row: String = (0..width)
            .map(|x| if skeleton.image.get_pixel(x, y) { '*' } else { '-' })
            .collect();
        println!("{row}");
    }
    println!(
        "stat={},{},{},{},{},{:016x},{:016x}",
        skeleton.stat.count,
        skeleton.stat.mode,
        skeleton.stat.median,
        skeleton.stat.median_frequency,
        skeleton.stat.histogram_bins,
        skeleton.stat.mean.to_bits(),
        skeleton.stat.deviation.to_bits(),
    );
}

fn main() {
    emit("horizontal-max-span", u16::MAX as usize, 1);
    emit("vertical-max-span", 1, u16::MAX as usize);
}
