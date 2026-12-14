#[path = "../../target/rust-reference/source-0062088c89645aac76c00e066deb7e8f53980dd7/src/statistic.rs"]
mod statistic;

use std::collections::HashMap;
use std::fmt::Display;
use std::panic::{catch_unwind, AssertUnwindSafe};
use statistic::{SampleStatBuilder, SimpleStatBuilder};

fn capture<T: Display>(operation: impl FnOnce() -> T) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value.to_string(),
        Err(_) => "panic".to_owned(),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    println!("simple-sum={}", capture(|| {
        let mut builder = SimpleStatBuilder::new();
        for _ in 0..46_342 { builder.add(46_340); }
        let stat = builder.build();
        format!("{},{:016x},{:016x}", stat.count, stat.mean.to_bits(), stat.deviation.to_bits())
    }));
    println!("simple-square={}", capture(|| {
        let mut builder = SimpleStatBuilder::new();
        builder.add(46_341);
        let stat = builder.build();
        format!("{},{:016x},{:016x}", stat.count, stat.mean.to_bits(), stat.deviation.to_bits())
    }));
    println!("median={}", capture(|| SampleStatBuilder::median(&[i32::MAX, i32::MAX])));
    println!("median-frequency={}", capture(|| {
        let histogram = HashMap::from([(1, i32::MAX), (2, 1)]);
        SampleStatBuilder::median_frequency(&[1, 2], &histogram)
    }));
}
