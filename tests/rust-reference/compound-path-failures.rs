use std::panic::{catch_unwind, AssertUnwindSafe};
use visioncortex::{CompoundPath, PathF64, PathI32, PointF64, Spline};

fn outcome(name: &str, operation: impl FnOnce()) {
    match catch_unwind(AssertUnwindSafe(operation)) {
        Ok(()) => println!("{name}=return"),
        Err(_) => println!("{name}=panic"),
    }
}

fn main() {
    std::panic::set_hook(Box::new(|_| {}));
    let empty = CompoundPath::new();
    outcome("empty-collection-svg", || {
        let (svg, offset) = empty.to_svg_string(true, PointF64::default(), None);
        assert!(svg.is_empty());
        assert_eq!(offset, PointF64::default());
    });

    let mut integer = CompoundPath::new();
    integer.add_path_i32(PathI32::new());
    outcome("empty-i32-svg", || { integer.to_svg_string(true, PointF64::default(), None); });

    let mut floating = CompoundPath::new();
    floating.add_path_f64(PathF64::new());
    outcome("empty-f64-svg", || { floating.to_svg_string(true, PointF64::default(), None); });

    let mut spline_path = CompoundPath::new();
    spline_path.add_spline(Spline::default());
    outcome("empty-spline-svg", || { spline_path.to_svg_string(true, PointF64::default(), None); });
    outcome("spline-reduce", || { spline_path.reduce(1.0); });
    outcome("spline-smooth", || { spline_path.smooth(1.0, 2.0, 10.0); });
}
