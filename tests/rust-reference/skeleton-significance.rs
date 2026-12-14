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
    let scores = [0, 1, 2, 3, 5, 10, 25, 50, 100, 255, 1000, u32::MAX]
        .iter()
        .map(|&threshold| format!("{threshold}:{}", image.significance(area, threshold)))
        .collect::<Vec<_>>()
        .join(",");
    println!("significance={scores}");
    let full_score = image.significance(area, u32::MAX);
    let transition_scores = [full_score.saturating_sub(1), full_score, full_score.saturating_add(1)]
        .iter()
        .map(|&threshold| format!("{threshold}:{}", image.significance(area, threshold)))
        .collect::<Vec<_>>()
        .join(",");
    println!("significance-transition={full_score}|{transition_scores}");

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

    for density in [2usize, 50, 98] {
        let rows: Vec<String> = (0..47).map(|y| {
            (0..83).map(|x| if (x * 17 + y * 29 + x * y * 3) % 100 < density { '*' } else { '-' }).collect()
        }).collect();
        let row_refs: Vec<&str> = rows.iter().map(String::as_str).collect();
        emit(&format!("density-{density:02}"), &row_refs);
    }

    let mut large = BinaryImage::new_w_h(64, 48);
    for y in 2..18 { for x in 2..18 { large.set_pixel(x, y, true); }}
    for y in 3..11 { for x in 25..45 { large.set_pixel(x, y, true); }}
    for y in 23..44 { for x in 4..8 { large.set_pixel(x, y, true); }}
    for y in 27..31 { for x in 20..49 { large.set_pixel(x, y, true); }}
    for y in 34..43 { for x in 54..61 { large.set_pixel(x, y, true); }}
    let large_rows: Vec<String> = (0..large.height)
        .map(|y| (0..large.width).map(|x| if large.get_pixel(x, y) { '*' } else { '-' }).collect())
        .collect();
    let large_refs: Vec<&str> = large_rows.iter().map(String::as_str).collect();
    emit("large-disconnected", &large_refs);

    let mut larger = BinaryImage::new_w_h(257, 193);
    let mut state = 0x4C93_B1D7u32;
    for y in 0..193 {
        for x in 0..257 {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            larger.set_pixel(x, y, state & 7 < 4);
        }
    }
    for y in 32..160 { for x in 80..177 { larger.set_pixel(x, y, true); } }
    for x in 0..257 { larger.set_pixel(x, 12, true); }
    let larger_rows: Vec<String> = (0..larger.height)
        .map(|y| (0..larger.width).map(|x| if larger.get_pixel(x, y) { '*' } else { '-' }).collect())
        .collect();
    let larger_refs: Vec<&str> = larger_rows.iter().map(String::as_str).collect();
    emit("larger-mixed-257x193", &larger_refs);

    let mut broad = BinaryImage::new_w_h(512, 512);
    let mut state = 0xA4C3_1F29u32;
    for y in 0..512 {
        for x in 0..512 {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            broad.set_pixel(x, y, state & 1 == 0);
        }
    }
    for y in 128..384 { for x in 128..384 { broad.set_pixel(x, y, true); } }
    for x in 0..512 { broad.set_pixel(x, 32, true); }
    let broad_rows: Vec<String> = (0..broad.height)
        .map(|y| (0..broad.width).map(|x| if broad.get_pixel(x, y) { '*' } else { '-' }).collect())
        .collect();
    let broad_refs: Vec<&str> = broad_rows.iter().map(String::as_str).collect();
    emit("larger-mixed-512x512", &broad_refs);

    let mut over_512 = vec![vec!['-'; 513]; 513];
    over_512[512][512] = '*';
    let over_512_rows: Vec<String> = over_512.into_iter().map(|row| row.into_iter().collect()).collect();
    let over_512_refs: Vec<&str> = over_512_rows.iter().map(String::as_str).collect();
    emit("single-pixel-513x513", &over_512_refs);

    let dense_rows: Vec<String> = (0..513).map(|_| "*".repeat(513)).collect();
    let dense_row_refs: Vec<&str> = dense_rows.iter().map(String::as_str).collect();
    emit("solid-foreground-513x513", &dense_row_refs);
}
