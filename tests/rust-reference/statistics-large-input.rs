use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::SampleStatBuilder;

fn capture(operation: impl FnOnce() -> String) -> String {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(value) => value,
        Err(_) => "panic".to_owned(),
    }
}

fn percentile(builder: &SampleStatBuilder, p: u32) -> String {
    capture(|| builder.percentile(p).to_string())
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let mut state = 0xA11C_E5E5_1234_5678u64;
    let mut builder = SampleStatBuilder::new();
    for _ in 0..16_384 {
        state = state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
        builder.add(((state >> 32) % 1024) as i32 - 512);
    }
    let rates = [0, 1, 25, 50, 90, 99, 100];
    for p in rates { println!("before-{p}={}", percentile(&builder, p)); }
    let sample = builder.build();
    println!(
        "sample={},{},{},{},{},{:016x},{:016x}",
        sample.count, sample.mode, sample.median, sample.median_frequency,
        sample.histogram_bins, sample.mean.to_bits(), sample.deviation.to_bits()
    );
    for p in rates { println!("after-{p}={}", percentile(&builder, p)); }

    let mut large_count = SampleStatBuilder::new();
    for i in 0..1_048_576 {
        large_count.add(if i & 1 == 0 { -1 } else { 1 });
    }
    for p in rates { println!("large-count-before-{p}={}", percentile(&large_count, p)); }
    let large_sample = large_count.build();
    println!(
        "large-count-sample={},{},{},{},{},{:016x},{:016x}",
        large_sample.count, large_sample.mode, large_sample.median,
        large_sample.median_frequency, large_sample.histogram_bins,
        large_sample.mean.to_bits(), large_sample.deviation.to_bits()
    );
    for p in rates { println!("large-count-after-{p}={}", percentile(&large_count, p)); }

    let mut extended_count = SampleStatBuilder::new();
    for i in 0..8_388_608 {
        extended_count.add(if i & 1 == 0 { -1 } else { 1 });
    }
    for p in rates { println!("extended-count-before-{p}={}", percentile(&extended_count, p)); }
    let extended_sample = extended_count.build();
    println!(
        "extended-count-sample={},{},{},{},{},{:016x},{:016x}",
        extended_sample.count, extended_sample.mode, extended_sample.median,
        extended_sample.median_frequency, extended_sample.histogram_bins,
        extended_sample.mean.to_bits(), extended_sample.deviation.to_bits()
    );
    for p in rates { println!("extended-count-after-{p}={}", percentile(&extended_count, p)); }
}
