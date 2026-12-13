use visioncortex::{Color, ColorI32, ColorSum};

fn main() {
    let mut sum = ColorSum { r: u32::MAX, g: 0, b: 0, a: u32::MAX, counter: u32::MAX };
    sum.add(&Color::new_rgba(2, 3, 4, 5));
    println!("sum-add={},{},{},{},{}", sum.r, sum.g, sum.b, sum.a, sum.counter);

    let mut underflow = ColorSum::new();
    underflow.sub(&Color::new(1, 0, 0));
    println!("sum-sub={},{},{},{},{}", underflow.r, underflow.g, underflow.b, underflow.a, underflow.counter);

    let mut merge = ColorSum { r: u32::MAX, g: 0, b: 0, a: 0, counter: u32::MAX };
    merge.merge(&ColorSum { r: 1, g: 0, b: 0, a: 0, counter: 1 });
    println!("sum-merge={},{},{},{},{}", merge.r, merge.g, merge.b, merge.a, merge.counter);

    let mut unmerge = ColorSum::new();
    unmerge.unmerge(&ColorSum { r: 1, g: 0, b: 0, a: 0, counter: 1 });
    println!("sum-unmerge={},{},{},{},{}", unmerge.r, unmerge.g, unmerge.b, unmerge.a, unmerge.counter);

    let thirds = ColorSum { r: 1024, g: 1, b: u32::MAX, a: 255, counter: 3 }.average();
    println!("sum-average-thirds={},{},{},{}", thirds.r, thirds.g, thirds.b, thirds.a);
    let wide_divisor = ColorSum { r: u32::MAX, g: 65535, b: 256, a: 0, counter: 256 }.average();
    println!("sum-average-wide-divisor={},{},{},{}", wide_divisor.r, wide_divisor.g, wide_divisor.b, wide_divisor.a);

    let max = ColorI32 { r: i32::MAX, g: 0, b: 0 };
    let one = ColorI32 { r: 1, g: 0, b: 0 };
    let min = ColorI32 { r: i32::MIN, g: 0, b: 0 };
    println!("i32-add={},{},{}", max.add(&one).r, max.add(&one).g, max.add(&one).b);
    println!("i32-diff={},{},{}", ColorI32 { r: 0, g: 0, b: 0 }.diff(&min).r, 0, 0);
    println!("i32-distance-squared={}", max.distance_squared(&ColorI32::default()));
    println!("i32-absolute-min={}", min.absolute());
}
