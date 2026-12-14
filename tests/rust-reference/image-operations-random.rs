use visioncortex::BinaryImage;

fn hex(bytes: &[u8]) -> String { bytes.iter().map(|byte| format!("{byte:02x}")).collect() }
fn mask(image: &BinaryImage) -> String { image.to_string().replace('\n', "/").trim_end_matches('/').to_owned() }
fn make(width: usize, height: usize, case: usize, salt: usize) -> BinaryImage {
    let mut image = BinaryImage::new_w_h(width, height);
    for y in 0..height { for x in 0..width {
        if (x * 17 + y * 31 + case * 13 + x * y + salt) % 11 < 5 { image.set_pixel(x, y, true); }
    }}
    image
}

fn main() {
    for case in 0..96 {
        let width = case % 32;
        let height = case * 7 % 19;
        let left = make(width, height, case, 0);
        let right = make(width, height, case, 4);
        let negative = left.negative();
        let diff = left.diff(&right);
        let union = left.union(&right);
        let intersect = left.intersect(&right);
        println!("{case}|{width}x{height}|left={}|{}|right={}|{}|negative={}|{}|diff={}|{}|union={}|{}|intersect={}|{}|count={}",
            hex(&left.pixels.to_bytes()), mask(&left),
            hex(&right.pixels.to_bytes()), mask(&right),
            hex(&negative.pixels.to_bytes()), mask(&negative),
            hex(&diff.pixels.to_bytes()), mask(&diff),
            hex(&union.pixels.to_bytes()), mask(&union),
            hex(&intersect.pixels.to_bytes()), mask(&intersect),
            left.diff_and_count(&right));
    }
    for (width, height) in [(usize::MAX, 0), (0, usize::MAX), (1usize << 32, 0)] {
        let left = BinaryImage::new_w_h(width, height);
        let right = BinaryImage::new_w_h(width, height);
        let negative = left.negative();
        let diff = left.diff(&right);
        println!("native-empty={width}x{height}|negative={}x{}:{}|diff={}x{}:{}|count={}",
            negative.width, negative.height, hex(&negative.pixels.to_bytes()),
            diff.width, diff.height, hex(&diff.pixels.to_bytes()), left.diff_and_count(&right));
        if height == 0 {
            let stroke = left.stroke(0);
            println!("native-empty-stroke={}x{}|pixels={}", stroke.width, stroke.height, stroke.pixels.to_bytes().len());
        }
    }
}
