use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{tile_map::TileMap, PointI32};

fn capture_add(map: &mut TileMap<i32>) -> &'static str {
    match catch_unwind(AssertUnwindSafe(|| map.add_point(PointI32::new(0, 0), 1))) {
        Ok(()) => "ok",
        Err(_) => "panic",
    }
}

fn explicit(name: &str, width: i32, height: i32, tile_size: i32) -> String {
    match catch_unwind(AssertUnwindSafe(|| TileMap::with_tile_size(width, height, tile_size))) {
        Err(_) => format!("{name}|construct=panic"),
        Ok(mut map) => format!("{name}|construct=ok|add={}", capture_add(&mut map)),
    }
}

fn default_map(name: &str, width: i32, height: i32) -> String {
    match catch_unwind(AssertUnwindSafe(|| TileMap::new(width, height))) {
        Err(_) => format!("{name}|construct=panic"),
        Ok(mut map) => format!("{name}|construct=ok|add={}", capture_add(&mut map)),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    for line in [
        default_map("default-max-zero", i32::MAX, 0),
        default_map("default-zero-max", 0, i32::MAX),
        explicit("explicit-max-zero", i32::MAX, 0, 2),
        explicit("explicit-zero-max", 0, i32::MAX, 2),
        explicit("explicit-min-width-zero-height", i32::MIN, 0, 2),
        explicit("explicit-near-max-addition", i32::MAX - 1, 0, 2),
        explicit("explicit-max-max-max-tile", i32::MAX, i32::MAX, i32::MAX),
        explicit("explicit-min-max-tile", i32::MIN, 0, i32::MAX),
        explicit("negative-width-zero-height", -10, 0, 2),
        explicit("negative-both", -10, -10, 2),
        explicit("negative-width-positive-height", -10, 10, 2),
        explicit("positive-width-negative-height", 10, -10, 2),
        explicit("zero-width-regular-height", 0, 100, 10),
        explicit("regular-width-zero-height", 100, 0, 10),
    ] { println!("{line}"); }
}
