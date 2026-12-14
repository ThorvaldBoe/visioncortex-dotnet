use visioncortex::{Color, ColorImage};
use visioncortex::color_clusters::{Runner, RunnerConfig};

fn main() {
    let mut image = ColorImage::new_w_h(4, 2);
    let colors = [
        Color::new_rgba(220, 30, 30, 255), Color::new_rgba(30, 220, 30, 255),
        Color::new_rgba(30, 30, 220, 255), Color::new_rgba(220, 220, 30, 255),
    ];
    for y in 0..2 {
        for x in 0..4 {
            image.set_pixel(x, y, &colors[(x + y * 2) % colors.len()]);
        }
    }
    let config = RunnerConfig {
        good_min_area: usize::MAX - (usize::MAX >> 2),
        good_max_area: usize::MAX,
        hollow_neighbours: usize::MAX,
        ..RunnerConfig::default()
    };
    let result = Runner::new(config, image).run();
    let view = result.view();
    println!("config|good-min={}|good-max={}|hollow-neighbours={}",
        usize::MAX - (usize::MAX >> 2), usize::MAX, usize::MAX);
    println!("dimensions={}x{}", view.width, view.height);
    println!("output-length={}", result.output_len());
    println!("output={}", view.clusters_output.iter().map(|index| index.0.to_string()).collect::<Vec<_>>().join(","));
    println!("areas={}", view.iter().map(|cluster| cluster.area().to_string()).collect::<Vec<_>>().join(","));
    println!("indices={}", view.cluster_indices.iter().map(|index| index.0.to_string()).collect::<Vec<_>>().join(","));
    println!("rgba={}", view.to_color_image().pixels.iter().map(u8::to_string).collect::<Vec<_>>().join(","));
}
