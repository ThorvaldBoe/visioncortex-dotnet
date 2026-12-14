use visioncortex::BinaryImage;

fn main() {
    let empty = BinaryImage::new_w_h(3, 3);
    let inverted = empty.negative();
    assert_eq!(empty.diff_and_count(&inverted), 16);
    assert_eq!(empty.diff(&inverted).pixels.to_bytes(), vec![0xff, 0xff]);
    assert_eq!(inverted.area(), 16);

    let mut one_pixel = BinaryImage::new_w_h(3, 3);
    one_pixel.set_pixel(0, 0, true);
    let inverted = one_pixel.negative();
    assert_eq!(one_pixel.diff_and_count(&inverted), 16);
    assert_eq!(one_pixel.diff(&inverted).pixels.to_bytes(), vec![0xff, 0xff]);

    println!("empty-vs-negative count=16 bytes=[ff,ff]");
    println!("one-pixel-vs-negative count=16 bytes=[ff,ff]");
}
