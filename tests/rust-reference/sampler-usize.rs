use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{BinaryImage, BinaryImageSampler, Color, ColorImage, GrayscaleSampler};

fn capture(action: impl FnOnce() -> usize) -> String {
    catch_unwind(AssertUnwindSafe(action)).map(|value| value.to_string()).unwrap_or_else(|_| "panic".to_owned())
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let binary_image = BinaryImage::from_string("*-*\n-**");
    let binary = BinaryImageSampler::new(&binary_image);
    println!("binary=size={};full={};empty={};invalid={}", binary.size(), binary.sample(0,0,binary.size(),binary.size()),
        binary.sample(usize::MAX,usize::MAX,usize::MAX,usize::MAX), capture(|| binary.sample(usize::MAX-1,0,usize::MAX,1)));

    let mut colors = ColorImage::new_w_h(2,2);
    colors.set_pixel(0,0,&Color::new_rgba(0,0,0,255));
    colors.set_pixel(1,0,&Color::new_rgba(127,127,127,255));
    colors.set_pixel(0,1,&Color::new_rgba(255,255,255,255));
    colors.set_pixel(1,1,&Color::new_rgba(64,64,64,255));
    let gray = GrayscaleSampler::new_with_size(&colors,2);
    println!("gray=size={};full={};empty={};invalid={}", gray.size(), gray.sample(0,0,2,2),
        gray.sample(usize::MAX,usize::MAX,usize::MAX,usize::MAX), capture(|| gray.sample(usize::MAX-1,0,usize::MAX,1)));
}
