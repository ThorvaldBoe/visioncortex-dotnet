use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{ColorImage, ImageEmbedding, SpiralWalker};

fn hex(values: &[u8]) -> String { values.iter().map(|value| format!("{value:02X}")).collect() }

fn emit_decoded(name: &str, image: ColorImage) {
    let mut bytes = Vec::with_capacity(128 * 128 * 3);
    for y in 0..128 { for x in 0..128 {
        let color = image.get_pixel(x, y);
        bytes.extend([color.r, color.g, color.b]);
    }}
    for (chunk, values) in bytes.chunks(512).enumerate() {
        println!("decoded|{name}|{chunk:03}|{}", hex(values));
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    for length in [0usize, 1, 2, 3, 14, 15, 62, 63, 49151, 49152, 49153, 65535, 65536, 1_048_577, 1_048_578, 2_097_154, 4_194_305, 16_777_217] {
        let name = format!("n{length}");
        let values = (0..length).map(|index| index as u8).collect::<Vec<_>>();
        let embedding = ImageEmbedding::load(values);
        let value0 = catch_unwind(AssertUnwindSafe(|| {
            let color = embedding.value_0th(); format!("{},{},{}", color.r, color.g, color.b)
        })).unwrap_or_else(|_| "panic".to_owned());
        let values1 = catch_unwind(AssertUnwindSafe(|| hex(&embedding.values_1st())))
            .unwrap_or_else(|_| "panic".to_owned());
        let values2 = catch_unwind(AssertUnwindSafe(|| hex(embedding.values_2nd())))
            .unwrap_or_else(|_| "panic".to_owned());
        println!("access|{name}|value0={value0}|values1={values1}|values2={values2}");

        match catch_unwind(AssertUnwindSafe(|| embedding.decode())) {
            Ok(image) => {
                println!("decode|{name}|returned");
                emit_decoded(&name, image);
            }
            Err(_) => println!("decode|{name}|panic"),
        }
    }
    let spiral_first = SpiralWalker::new(128).take(8).map(|(x, y)| format!("{x},{y}")).collect::<Vec<_>>().join(";");
    println!("spiral-first|{spiral_first}");
    for size in [3usize, 5, 7, 9, 16] {
        let points = SpiralWalker::new(size).map(|(x, y)| format!("{x},{y}")).collect::<Vec<_>>().join(";");
        println!("spiral|{size}|{points}");
    }
}
