use visioncortex::Matrix;

fn bits(matrix: Matrix<4, 4>) -> String {
    matrix.m.iter().flatten()
        .map(|value| {
            if value.is_nan() { "nan".to_string() }
            else { format!("{:016x}", value.to_bits()) }
        })
        .collect::<Vec<_>>()
        .join(",")
}

fn emit(name: &str, matrix: Matrix<4, 4>) {
    match matrix.inv() {
        Some(inverse) => println!("{name}={}", bits(inverse)),
        None => println!("{name}=none"),
    }
}

fn main() {
    let nan = f64::NAN;
    let inf = f64::INFINITY;
    let neg_inf = f64::NEG_INFINITY;
    let subnormal = f64::from_bits(1);
    emit("nan-later-pivots", Matrix::new([
        [2.0, 1.0, 0.0, 1.0], [1.0, nan, 2.0, 0.0],
        [0.0, 1.0, 3.0, 1.0], [1.0, 0.0, 1.0, 4.0],
    ]));
    emit("nan-all-candidate-row", Matrix::new([
        [1.0, 0.0, 0.0, 0.0], [nan, 2.0, 1.0, 0.0],
        [f64::from_bits(0xfff8_0000_0000_0001), 1.0, 3.0, 1.0],
        [f64::from_bits(0x7ff8_0000_0000_0021), 0.0, 1.0, 4.0],
    ]));
    emit("mixed-infinity-pivots", Matrix::new([
        [inf, 1.0, 0.0, 0.0], [1.0, neg_inf, 1.0, 0.0],
        [0.0, 1.0, 2.0, 1.0], [0.0, 0.0, 1.0, 3.0],
    ]));
    emit("infinity-after-nan-pivot", Matrix::new([
        [nan, 1.0, 0.0, 1.0], [f64::from_bits(0xfff8_0000_0000_0001), 2.0, 1.0, 0.0],
        [1.0, 0.0, inf, 1.0], [0.0, 1.0, 1.0, 4.0],
    ]));
    emit("subnormal-leading-pivot", Matrix::new([
        [subnormal, 0.0, 0.0, 0.0], [1.0, 1.0, 0.0, 0.0],
        [0.0, 0.0, subnormal, 0.0], [0.0, 0.0, 0.0, 1.0],
    ]));
    emit("singular-after-nonfinite-candidate", Matrix::new([
        [0.0, 1.0, 2.0, 3.0], [0.0, 2.0, 4.0, 6.0],
        [nan, 1.0, 0.0, 1.0], [inf, 0.0, 1.0, 2.0],
    ]));
}
