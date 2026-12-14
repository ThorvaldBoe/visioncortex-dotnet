use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::BinaryImage;

fn capture<T: std::fmt::Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let empty = BinaryImage::new_w_h(0, 0).to_clusters(false);
    println!("empty|len={}|is-empty={}|max-index={}", empty.len(), empty.is_empty(),
        capture(|| empty.get_cluster(usize::MAX).size()));
    let native_empty = BinaryImage::new_w_h(usize::MAX, 0).to_clusters(false);
    println!("native-empty|len={}|is-empty={}", native_empty.len(), native_empty.is_empty());

    let image = BinaryImage::from_string("*---\n----\n--**\n");
    let clusters = image.to_clusters(false);
    println!("clusters|len={}|is-empty={}", clusters.len(), clusters.is_empty());
    for index in 0..clusters.len() {
        println!("cluster={index}|size={}", clusters.get_cluster(index).size());
    }
    println!("max-index={}", capture(|| clusters.get_cluster(usize::MAX).size()));
}
