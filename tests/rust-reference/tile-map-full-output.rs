use std::fmt::Write;
use visioncortex::{BoundingRect, PointI32, TileMap};

struct Lcg(u64);
impl Lcg {
    fn new(seed: u64) -> Self { Self(seed ^ 0x9E37_79B9_7F4A_7C15) }
    fn next(&mut self) -> u64 {
        self.0 = self.0.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
        self.0
    }
    fn range(&mut self, low: i32, high: i32) -> i32 { low + (self.next() % (high - low) as u64) as i32 }
}

fn main() {
    let mut map = TileMap::with_tile_size(83, 61, 9);
    let mut rng = Lcg::new(0x51A7);
    let mut rects = Vec::new();
    for i in 0..20 {
        let x = rng.range(-12, 96);
        let y = rng.range(-12, 74);
        let w = rng.range(1, 38);
        let h = rng.range(1, 34);
        let rect = BoundingRect::new_x_y_w_h(x, y, w, h);
        map.add_rect(&rect, 1000 + i);
        rects.push(rect);
    }
    let mut points = Vec::new();
    for i in 0..30 {
        let point = PointI32::new(rng.range(-12, 96), rng.range(-12, 74));
        map.add_point(point, i);
        points.push(point);
    }

    let mut out = String::new();
    writeln!(out, "grid={}x{} size={}", (83 + 8) / 9, (61 + 8) / 9, 9).unwrap();
    for (i, point) in points.iter().enumerate() {
        let values = map.query_point(point).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
        writeln!(out, "point={i} {},{} [{values}]", point.x, point.y).unwrap();
    }
    for (i, rect) in rects.iter().enumerate() {
        let mut buckets = map.query_rect(rect).iter().map(|bucket| {
            let mut values = bucket.to_vec();
            values.sort();
            values.iter().map(ToString::to_string).collect::<Vec<_>>().join(",")
        }).collect::<Vec<_>>();
        buckets.sort();
        writeln!(out, "rect={i} [{}]", buckets.join("/" )).unwrap();
    }

    let mut large = TileMap::with_tile_size(513, 385, 16);
    let mut large_rects = Vec::new();
    for i in 0..48 {
        let rect = BoundingRect::new_x_y_w_h(rng.range(-24, 550), rng.range(-24, 420), rng.range(1, 70), rng.range(1, 55));
        large.add_rect(&rect, 2000 + i);
        large_rects.push(rect);
    }
    let mut large_points = Vec::new();
    for i in 0..80 {
        let point = PointI32::new(rng.range(-24, 550), rng.range(-24, 420));
        large.add_point(point, 3000 + i);
        large_points.push(point);
    }
    writeln!(out, "large-grid={}x{} size={}", (513 + 15) / 16, (385 + 15) / 16, 16).unwrap();
    for (i, point) in large_points.iter().enumerate() {
        let values = large.query_point(point).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
        writeln!(out, "large-point={i} {},{} [{values}]", point.x, point.y).unwrap();
    }
    for (i, rect) in large_rects.iter().enumerate() {
        let mut buckets = large.query_rect(rect).iter().map(|bucket| {
            let mut values = bucket.to_vec(); values.sort();
            values.iter().map(ToString::to_string).collect::<Vec<_>>().join(",")
        }).collect::<Vec<_>>();
        buckets.sort();
        writeln!(out, "large-rect={i} [{}]", buckets.join("/" )).unwrap();
    }

    let mut million = TileMap::with_tile_size(1000, 1000, 1);
    million.add_point(PointI32::new(100, 100), 1);
    million.add_point(PointI32::new(500, 500), 2);
    million.add_point(PointI32::new(1001, 1001), 3);
    let perimeter = BoundingRect::new_x_y_w_h(100, 100, 800, 800);
    million.add_rect(&perimeter, 7);
    writeln!(out, "million-grid={}x{} buckets={}", 1000, 1000, 1000 * 1000).unwrap();
    for (name, point) in [
        ("top-left", PointI32::new(100, 100)),
        ("center", PointI32::new(500, 500)),
        ("bottom-right-clamped", PointI32::new(999, 999)),
        ("outside-clamped", PointI32::new(2000, 2000)),
    ] {
        let values = million.query_point(&point).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
        writeln!(out, "million-point={name} [{values}]").unwrap();
    }
    let mut boundary_buckets = million.query_rect(&perimeter).iter().map(|bucket| {
        let mut values = bucket.to_vec(); values.sort();
        values.iter().map(ToString::to_string).collect::<Vec<_>>().join(",")
    }).collect::<Vec<_>>();
    boundary_buckets.sort();
    writeln!(out, "million-perimeter-count={} [{}]", boundary_buckets.len(), boundary_buckets.join("/" )).unwrap();

    let mut two_million = TileMap::with_tile_size(2048, 1024, 1);
    for (name, point, value) in [
        ("top-left", PointI32::new(0, 0), 11),
        ("center", PointI32::new(1024, 512), 12),
        ("bottom-right", PointI32::new(2047, 1023), 13),
        ("outside-clamped", PointI32::new(3000, 2000), 14),
    ] {
        two_million.add_point(point, value);
        let values = two_million.query_point(&point).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
        writeln!(out, "two-million-point={name} [{values}]").unwrap();
    }
    let medium_perimeter = BoundingRect::new_x_y_w_h(200, 100, 100, 80);
    two_million.add_rect(&medium_perimeter, 15);
    let mut medium_boundary = two_million.query_rect(&medium_perimeter).iter().map(|bucket| {
        let mut values = bucket.to_vec(); values.sort();
        values.iter().map(ToString::to_string).collect::<Vec<_>>().join(",")
    }).collect::<Vec<_>>();
    medium_boundary.sort();
    writeln!(out, "two-million-grid={}x{} buckets={}", 2048, 1024, 2048 * 1024).unwrap();
    writeln!(out, "two-million-perimeter-count={} [{}]", medium_boundary.len(), medium_boundary.join("/" )).unwrap();

    let mut over_two_million = TileMap::with_tile_size(2049, 1024, 1);
    over_two_million.add_point(PointI32::new(2048, 1023), 17);
    over_two_million.add_point(PointI32::new(3000, 2000), 18);
    let large_perimeter = BoundingRect::new_x_y_w_h(2045, 1020, 4, 3);
    over_two_million.add_rect(&large_perimeter, 19);
    let large_boundary = over_two_million.query_rect(&large_perimeter).iter().map(|bucket| {
        let mut values = bucket.to_vec(); values.sort();
        values.iter().map(ToString::to_string).collect::<Vec<_>>().join(",")
    }).collect::<Vec<_>>();
    let mut large_boundary = large_boundary;
    large_boundary.sort();
    writeln!(out, "over-two-million-grid={}x{} buckets={}", 2049, 1024, 2049 * 1024).unwrap();
    let last = over_two_million.query_point(&PointI32::new(2048, 1023)).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
    writeln!(out, "over-two-million-last [{last}]").unwrap();
    let outside = over_two_million.query_point(&PointI32::new(3000, 2000)).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
    writeln!(out, "over-two-million-outside [{outside}]").unwrap();
    writeln!(out, "over-two-million-perimeter-count={} [{}]", large_boundary.len(), large_boundary.join("/" )).unwrap();

    let mut four_million = TileMap::with_tile_size(4096, 1024, 1);
    four_million.add_point(PointI32::new(4095, 1023), 21);
    four_million.add_point(PointI32::new(5000, 2000), 22);
    let edge_rect = BoundingRect::new_x_y_w_h(4093, 1020, 3, 3);
    four_million.add_rect(&edge_rect, 23);
    writeln!(out, "four-million-grid={}x{} buckets={}", 4096, 1024, 4096 * 1024).unwrap();
    let last = four_million.query_point(&PointI32::new(4095, 1023)).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
    writeln!(out, "four-million-last [{last}]").unwrap();
    let outside = four_million.query_point(&PointI32::new(5000, 2000)).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
    writeln!(out, "four-million-outside [{outside}]").unwrap();
    let boundary = four_million.query_rect(&edge_rect).iter().map(|bucket| {
        let mut values = bucket.to_vec(); values.sort();
        values.iter().map(ToString::to_string).collect::<Vec<_>>().join(",")
    }).collect::<Vec<_>>();
    let mut boundary = boundary;
    boundary.sort();
    writeln!(out, "four-million-perimeter-count={} [{}]", boundary.len(), boundary.join("/" )).unwrap();

    let mut just_over_four_million = TileMap::with_tile_size(4097, 1024, 1);
    just_over_four_million.add_point(PointI32::new(4096, 1023), 31);
    just_over_four_million.add_point(PointI32::new(5000, 2000), 32);
    let last_rect = BoundingRect::new_x_y_w_h(4094, 1021, 3, 3);
    just_over_four_million.add_rect(&last_rect, 33);
    writeln!(out, "just-over-four-million-grid={}x{} buckets={}", 4097, 1024, 4097 * 1024).unwrap();
    let last = just_over_four_million.query_point(&PointI32::new(4096, 1023)).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
    writeln!(out, "just-over-four-million-last [{last}]").unwrap();
    let outside = just_over_four_million.query_point(&PointI32::new(5000, 2000)).iter().map(ToString::to_string).collect::<Vec<_>>().join(",");
    writeln!(out, "just-over-four-million-outside [{outside}]").unwrap();
    let boundary = just_over_four_million.query_rect(&last_rect).iter().map(|bucket| {
        let mut values = bucket.to_vec(); values.sort();
        values.iter().map(ToString::to_string).collect::<Vec<_>>().join(",")
    }).collect::<Vec<_>>();
    let mut boundary = boundary;
    boundary.sort();
    writeln!(out, "just-over-four-million-perimeter-count={} [{}]", boundary.len(), boundary.join("/" )).unwrap();
    print!("{out}");
}
