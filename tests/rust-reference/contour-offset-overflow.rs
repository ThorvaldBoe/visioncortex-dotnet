use std::fmt::Write;
use visioncortex::{clusters::Cluster, BinaryImage, PathSimplifyMode, PointI32};

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let image = BinaryImage::from_string("*");
    let result = std::panic::catch_unwind(|| {
        Cluster::image_to_compound_path(
            &PointI32 { x: i32::MAX, y: 0 },
            &image,
            PathSimplifyMode::None,
            0.0,
            0.0,
            0,
            0.0,
        )
    });
    match result {
        Err(_) => {
            assert!(cfg!(debug_assertions));
            println!("contour_offset=panic");
        }
        Ok(path) => {
            assert!(!cfg!(debug_assertions));
            let mut output = String::new();
            for element in path.paths {
                if let visioncortex::CompoundPathElement::PathI32(path) = element {
                    for point in path.path {
                        write!(output, "{},{};", point.x, point.y).unwrap();
                    }
                }
            }
            assert_eq!(output, "2147483647,0;-2147483648,0;-2147483648,1;2147483647,1;2147483647,0;");
            println!("contour_offset={output}");
        }
    }
}
