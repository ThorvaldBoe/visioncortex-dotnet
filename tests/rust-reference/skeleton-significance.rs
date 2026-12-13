use visioncortex::{BinaryImage, PointI32, Shape};

fn emit(name: &str, rows: &[&str]) {
    let image = BinaryImage::from_string(&rows.join("\n"));
    let skeleton = image.to_skeleton();
    println!("[{name}]");
    println!("size={}x{}", skeleton.image.width, skeleton.image.height);
    for y in 0..skeleton.image.height {
        let row: String = (0..skeleton.image.width)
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
    let area = (image.width * image.height) as u64;
    let scores = [0, 1, 5, 25, u32::MAX]
        .iter()
        .map(|&threshold| format!("{threshold}:{}", image.significance(area, threshold)))
        .collect::<Vec<_>>()
        .join(",");
    println!("significance={scores}");

    let mut shifted = image.clone();
    shifted.set_pixel(0, 0, !image.get_pixel(0, 0));
    println!("diff-count={}", image.diff_and_count(&shifted));
    println!("clustered-diff={}", image.clustered_diff(&shifted));
    let boundary = Shape::image_boundary_list(&image);
    let first = boundary.first().copied().unwrap_or(PointI32 { x: -1, y: -1 });
    println!("boundary={} {},{}", boundary.len(), first.x, first.y);
}

fn main() {
    emit("single", &["*"]);
    emit("solid-3x3", &["***", "***", "***"]);
    emit("donut", &[
        "*******", "*-----*", "*-----*", "*-----*", "*-----*", "*-----*", "*******",
    ]);
    emit("asymmetric", &[
        "---*****---", "--*******--", "-*********-", "***********", "*****--****",
        "*****--****", "***********", "--*******--", "---*****---",
    ]);
    emit("thin-cross", &["--*--", "--*--", "*****", "--*--", "--*--"]);
    emit("disconnected-blocks", &[
        "---------------", "-***-----*****-", "-***-----*****-", "---------*****-",
        "---------------", "---**----------", "---**----------",
    ]);
    emit("diagonally-touching-blocks", &["**----", "**----", "----**", "----**"]);

    let mut state = 0x5A17_2026u32;
    let rows: Vec<String> = (0..19)
        .map(|_| {
            (0..31)
                .map(|_| {
                    state ^= state << 13;
                    state ^= state >> 17;
                    state ^= state << 5;
                    if state & 7 < 4 { '*' } else { '-' }
                })
                .collect()
        })
        .collect();
    let row_refs: Vec<&str> = rows.iter().map(String::as_str).collect();
    emit("seeded-random", &row_refs);
}
