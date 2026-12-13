use visioncortex::Matrix;

fn bits(matrix: Matrix<3, 3>) -> String {
    matrix.m.iter().flatten()
        .map(|value| {
            if value.is_nan() { "nan".to_string() }
            else { format!("{:016x}", value.to_bits()) }
        })
        .collect::<Vec<_>>()
        .join(",")
}

fn emit(name: &str, matrix: Matrix<3, 3>) {
    match matrix.inv() {
        Some(inverse) => println!("{name}={}", bits(inverse)),
        None => println!("{name}=none"),
    }
}

fn main() {
    let nan = f64::NAN;
    let negative_payload_nan = f64::from_bits(0xfff8_0000_0000_0001);
    let subnormal = f64::from_bits(1);
    emit("nan-middle-candidate", Matrix::new([
        [1.0, 2.0, 0.0], [nan, 3.0, 1.0], [6.0, 7.0, 2.0],
    ]));
    emit("negative-nan-payload-candidate", Matrix::new([
        [2.0, 1.0, 0.0], [negative_payload_nan, 4.0, 1.0], [1.0, 0.0, 3.0],
    ]));
    emit("all-nan-first-column", Matrix::new([
        [nan, 1.0, 2.0], [negative_payload_nan, 3.0, 4.0],
        [f64::from_bits(0x7ff8_0000_0000_0021), 5.0, 6.0],
    ]));
    emit("multiple-infinities", Matrix::new([
        [f64::INFINITY, 1.0, 0.0], [1.0, f64::NEG_INFINITY, 1.0], [0.0, 1.0, 2.0],
    ]));
    emit("infinity-nan-mix", Matrix::new([
        [1.0, f64::INFINITY, 2.0], [negative_payload_nan, 3.0, 1.0], [4.0, 5.0, f64::INFINITY],
    ]));
    emit("signed-zero-pivots", Matrix::new([
        [-0.0, 1.0, 0.0], [0.0, -0.0, 1.0], [0.0, 2.0, 3.0],
    ]));
    emit("subnormal-diagonal", Matrix::new([
        [subnormal, 0.0, 0.0], [1.0, 1.0, 0.0], [0.0, 0.0, subnormal],
    ]));
    emit("nan-candidate-singular", Matrix::new([
        [0.0, 1.0, 1.0], [0.0, 2.0, 2.0], [nan, 0.0, 1.0],
    ]));

}
