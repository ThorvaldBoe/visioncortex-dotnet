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
    print!("{out}");
}
