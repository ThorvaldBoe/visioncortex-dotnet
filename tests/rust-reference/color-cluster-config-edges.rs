use visioncortex::{Color, ColorImage};
use visioncortex::color_clusters::{color_same, Runner, RunnerConfig};
use std::panic::{catch_unwind, AssertUnwindSafe};

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut image = ColorImage::new_w_h(2, 2);
    for y in 0..2 {
        for x in 0..2 {
            image.set_pixel(x, y, &Color::new_rgba(17, 51, 204, 128));
        }
    }

    let config = RunnerConfig { batch_size: -1, ..RunnerConfig::default() };
    let result = Runner::new(config, image).run();
    let view = result.view();
    let indices = view.cluster_indices.iter().map(|index| index.0.to_string()).collect::<Vec<_>>().join(",");
    let output = view.clusters_output.iter().map(|index| index.0.to_string()).collect::<Vec<_>>().join(",");
    let pixels = view.pixels.iter().map(u8::to_string).collect::<Vec<_>>().join(",");
    println!("dimensions={}x{}", view.width, view.height);
    println!("output={output}");
    println!("indices={indices}");
    println!("rgba={pixels}");

    for (name, width, height) in [("zero-zero", 0usize, 0usize), ("zero-wide", 0usize, 4usize), ("zero-tall", 4usize, 0usize)] {
        let empty = Runner::new(RunnerConfig::default(), ColorImage::new_w_h(width, height)).run();
        let view = empty.view();
        assert_eq!(view.width, width as u32);
        assert_eq!(view.height, height as u32);
        assert!(view.cluster_indices.is_empty());
        assert!(view.clusters_output.is_empty());
        println!("empty-{name}|{}x{}|output={}|indices={}|rgba={}",
            view.width, view.height, view.clusters_output.len(), view.cluster_indices.len(), view.pixels.len());
    }

    for (name, width, height) in [
        ("max-width", usize::MAX, 0usize),
        ("max-height", 0usize, usize::MAX),
        ("cast-wrap-width", 1usize << 32, 0usize),
    ] {
        let result = Runner::new(RunnerConfig::default(), ColorImage::new_w_h(width, height)).run();
        let (view_width, view_height, output_len, indices_len, pixels_len, view_image_width, view_image_height) = {
            let view = result.view();
            let rendered = view.to_color_image();
            (view.width, view.height, view.clusters_output.len(), view.cluster_indices.len(), view.pixels.len(), rendered.width, rendered.height)
        };
        let taken = result.take_image();
        println!("empty-native|{name}|view={view_width}x{view_height};output={output_len};indices={indices_len};pixels={pixels_len};view-image={}x{};take-image={}x{}",
            view_image_width, view_image_height, taken.width, taken.height);
    }

    let red = Color::new_rgba(255, 0, 0, 255);
    let cyan = Color::new_rgba(0, 255, 255, 255);
    for shift in [-1, 8, 32] {
        let result = catch_unwind(AssertUnwindSafe(|| color_same(red, cyan, shift, 0)));
        if cfg!(debug_assertions) {
            assert!(result.is_err(), "shift {shift} should panic in a debug Rust build");
            println!("color-same-shift-{shift}=panic");
        } else {
            match result {
                Ok(value) => {
                    assert!(!value, "shift {shift} should match the pinned release result");
                    println!("color-same-shift-{shift}={value}");
                }
                Err(_) => println!("color-same-shift-{shift}=panic"),
            }
        }
    }

    let mut invalid = RunnerConfig::default();
    invalid.is_same_color_a = 8;
    let builder = catch_unwind(AssertUnwindSafe(|| Runner::new(invalid, ColorImage::new()).builder()));
    assert!(builder.is_err(), "is_same_color_a >= 8 must fail while building");
    println!("builder-shift-eight=panic");
}
