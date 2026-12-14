use std::fmt::Write;
use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{clusters::Cluster, BinaryImage, CompoundPathElement, PathSimplifyMode};

fn emit_path(cluster: &Cluster, out: &mut String) {
    let result = catch_unwind(AssertUnwindSafe(|| cluster.to_compound_path(PathSimplifyMode::None, 0.0, 0.0, 0, 0.0)));
    match result {
        Err(_) => { write!(out, " panic").unwrap(); }
        Ok(path) => {
            write!(out, " paths={}", path.paths.len()).unwrap();
            for element in &path.paths {
                match element {
                    CompoundPathElement::PathI32(path) => {
                        write!(out, " [").unwrap();
                        for (index, point) in path.path.iter().enumerate() {
                            if index > 0 { write!(out, ";").unwrap(); }
                            write!(out, "{},{}", point.x, point.y).unwrap();
                        }
                        write!(out, "]").unwrap();
                    }
                    _ => panic!("None mode must produce integer paths"),
                }
            }
        }
    }
}

fn emit_topology(name: &str, image: &BinaryImage, out: &mut String) {
    for diagonal in [false, true] {
        let clusters = image.to_clusters(diagonal);
        writeln!(out, "[topology={name} diagonal={}] clusters={}", if diagonal { 8 } else { 4 }, clusters.len()).unwrap();
        for (index, cluster) in clusters.iter().enumerate() {
            write!(out, "cluster={index} size={} rect={},{},{},{}", cluster.size(), cluster.rect.left, cluster.rect.top, cluster.rect.right, cluster.rect.bottom).unwrap();
            emit_path(cluster, out);
            writeln!(out).unwrap();
        }
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut out = String::new();
    for mask in 0u16..512 {
        let mut image = BinaryImage::new_w_h(3, 3);
        for index in 0..9 {
            image.set_pixel(index % 3, index / 3, mask & (1 << index) != 0);
        }
        for diagonal in [false, true] {
            let clusters = image.to_clusters(diagonal);
            writeln!(out, "[mask={mask:03x} diagonal={}] clusters={}", if diagonal { 8 } else { 4 }, clusters.len()).unwrap();
            for (index, cluster) in clusters.iter().enumerate() {
                write!(out, "cluster={index} size={} rect={},{},{},{}", cluster.size(), cluster.rect.left, cluster.rect.top, cluster.rect.right, cluster.rect.bottom).unwrap();
                emit_path(cluster, &mut out);
                writeln!(out).unwrap();
            }
        }
    }

    let mut state = 0xC0FFEEu64 ^ 0x9E3779B97F4A7C15;
    for case in 0..64 {
        let width = 4 + case % 6;
        let height = 4 + (case * 7) % 5;
        let density = [5u64, 9, 13][case % 3];
        let mut image = BinaryImage::new_w_h(width, height);
        for y in 0..height {
            for x in 0..width {
                state = state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
                image.set_pixel(x, y, (state >> 60) < density);
            }
        }
        for diagonal in [false, true] {
            let clusters = image.to_clusters(diagonal);
            writeln!(out, "[random={case:02} size={width}x{height} diagonal={}] clusters={}", if diagonal { 8 } else { 4 }, clusters.len()).unwrap();
            for (index, cluster) in clusters.iter().enumerate() {
                write!(out, "cluster={index} size={} rect={},{},{},{}", cluster.size(), cluster.rect.left, cluster.rect.top, cluster.rect.right, cluster.rect.bottom).unwrap();
                emit_path(cluster, &mut out);
                writeln!(out).unwrap();
            }
        }
    }

    let topologies = [
        ("adjacent-holes", "***********\n*---------*\n*-**-**---*\n*-**-**---*\n*---------*\n*-*-------*\n*---------*\n***********\n"),
        ("diagonal-touch-holes", "*********\n*-------*\n*-**----*\n*--**---*\n*-------*\n*---**--*\n*----**-*\n*-------*\n*********\n"),
        ("one-pixel-bridges", "***********\n*----*----*\n*----*----*\n***********\n*----*----*\n*----*----*\n***********\n"),
        ("edge-notches", "***-******\n**--******\n**********\n******--**\n******-***\n**********\n"),
        ("thin-corridor-and-cavity", "***********\n*---------*\n*-*******-*\n*-*-----*-*\n*-*-----*-*\n*-*******-*\n*----*----*\n*----*----*\n***********\n"),
        ("diagonal-spurs", "*----------\n-**--------\n--**-------\n---********\n---*------*\n---*------*\n---********\n-----------\n*****------\n*---*------\n*****------\n"),
    ];
    for (name, mask) in topologies {
        emit_topology(name, &BinaryImage::from_string(mask), &mut out);
    }
    print!("{out}");
}
