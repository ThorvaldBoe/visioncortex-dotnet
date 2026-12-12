use visioncortex::{Color, ColorImage};
use visioncortex::color_clusters::{Runner, RunnerConfig};

fn main() {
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
}
