use visioncortex::{AverageShape, BinaryImage};
use std::panic::{catch_unwind, AssertUnwindSafe};

fn mask(image: &BinaryImage) -> String { image.to_string().replace('\n', "/").trim_end_matches('/').to_owned() }
fn pair(name: &str, from: &str, to: &str, lines: &mut Vec<String>) {
    let result = AverageShape::average_shape_between(BinaryImage::from_string(from), BinaryImage::from_string(to));
    lines.push(format!("between|{name}|{}", result.as_ref().map(mask).unwrap_or_else(|| "none".to_owned())));
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut lines = Vec::new();
    let from = "***\n***\n***\n";
    let to = "---\n-*-\n---\n";
    pair("center", from, to, &mut lines);
    pair("disconnected", "*--\n", "--*\n", &mut lines);
    pair("nested", "-------\n--***--\n--***--\n--***--\n-------\n", "-------\n-*****-\n-*****-\n-*****-\n-------\n", &mut lines);
    pair("empty", "", "", &mut lines);
    pair("identical", "-**-\n-**-\n", "-**-\n-**-\n", &mut lines);

    let mismatch = catch_unwind(AssertUnwindSafe(|| {
        AverageShape::average_shape_between(BinaryImage::from_string("**\n"), BinaryImage::from_string("**\n**\n"))
    }));
    lines.push(format!("between|mismatched-dimensions|{}", if mismatch.is_err() { "panic" } else { "returned" }));

    let mut rejected = AverageShape::new();
    let rejected_init = rejected.init(BinaryImage::from_string("*--\n"), BinaryImage::from_string("--*\n"));
    lines.push(format!("rejected-processor|init={rejected_init}|result={}", mask(&rejected.result())));

    let mut processor = AverageShape::new();
    let initialized = processor.init(BinaryImage::from_string(from), BinaryImage::from_string(to));
    let mut ticks = Vec::new();
    for _ in 0..8 {
        let done = processor.tick();
        ticks.push(done.to_string());
        if done { break; }
    }
    lines.push(format!("processor|init={initialized}|ticks={}|result={}", ticks.join(","), mask(&processor.result())));

    processor.reset();
    let mut reset_ticks = Vec::new();
    for _ in 0..8 {
        let done = processor.tick();
        reset_ticks.push(done.to_string());
        if done { break; }
    }
    lines.push(format!("processor-reset|ticks={}|result={}", reset_ticks.join(","), mask(&processor.result())));

    let mut standard = AverageShape::new();
    standard.init_circle_square();
    let standard = standard.result();
    lines.push(format!("circle-square|{}x{}|{}", standard.width, standard.height, mask(&standard)));
    println!("{}", lines.join("\n"));
}
