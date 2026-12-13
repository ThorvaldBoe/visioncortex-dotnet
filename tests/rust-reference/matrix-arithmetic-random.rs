use visioncortex::Matrix;

fn next(state: &mut u64) -> u64 {
    *state = state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
    *state
}

fn value(state: &mut u64) -> f64 {
    let mantissa = ((next(state) >> 32) % 20001) as i32 - 10000;
    let exponent = (next(state) % 31) as i32 - 15;
    mantissa as f64 / 256.0 * 2.0_f64.powi(exponent)
}

fn bits(values: impl IntoIterator<Item = f64>) -> String {
    values.into_iter().map(|item| format!("{:016x}", item.to_bits()))
        .collect::<Vec<_>>().join(",")
}

fn emit<const R: usize, const K: usize, const C: usize>(case: usize, state: &mut u64) {
    let mut left = [[0.0; K]; R];
    let mut right = [[0.0; C]; K];
    let mut vector = [0.0; K];
    for row in 0..R { for column in 0..K { left[row][column] = value(state); } }
    for row in 0..K { for column in 0..C { right[row][column] = value(state); } }
    for item in &mut vector { *item = value(state); }
    let scalar = value(state);

    let left_matrix = Matrix::new(left);
    let right_matrix = Matrix::new(right);
    let product = left_matrix.dot_mm_small(&right_matrix);
    let vector_product = left_matrix.dot_mv(&vector);
    let dot = Matrix::<1, K>::dot_vv(&left[0], &vector);
    let transpose = left_matrix.transpose();
    let mut scaled = left_matrix.clone();
    scaled.scale(scalar);
    let epsilon = 2.0_f64.powi(-10);
    let mut comparison = left;
    comparison[0][0] += if case % 2 == 0 { epsilon } else { epsilon * 2.0 };
    let equal = left_matrix.eq(&Matrix::new(comparison), epsilon);

    println!("case={case:03}|shape={R}x{K}x{C}|left={}|right={}|vector={}|scalar={:016x}|mm={}|mv={}|dot={:016x}|transpose={}|scale={}|comparison={}|epsilon={:016x}|eq={}",
        bits(left.iter().flatten().copied()),
        bits(right.iter().flatten().copied()),
        bits(vector),
        scalar.to_bits(),
        bits(product.m.iter().flatten().copied()),
        bits(vector_product),
        dot.to_bits(),
        bits(transpose.m.iter().flatten().copied()),
        bits(scaled.m.iter().flatten().copied()),
        bits(comparison.iter().flatten().copied()),
        epsilon.to_bits(),
        equal,
    );
}

fn dispatch<const K: usize, const C: usize>(case: usize, state: &mut u64, rows: usize) {
    match rows {
        1 => emit::<1, K, C>(case, state), 2 => emit::<2, K, C>(case, state),
        3 => emit::<3, K, C>(case, state), 4 => emit::<4, K, C>(case, state),
        5 => emit::<5, K, C>(case, state), 6 => emit::<6, K, C>(case, state),
        7 => emit::<7, K, C>(case, state), 8 => emit::<8, K, C>(case, state),
        9 => emit::<9, K, C>(case, state), 10 => emit::<10, K, C>(case, state),
        _ => unreachable!(),
    }
}

fn run() {
    let shapes = [
        (1, 1, 1), (2, 2, 3), (3, 4, 2), (4, 3, 5), (5, 7, 1), (6, 2, 4),
        (7, 5, 3), (8, 1, 6), (9, 3, 2), (10, 10, 10), (2, 7, 9), (3, 8, 1),
        (4, 9, 6), (5, 1, 10), (7, 10, 4), (8, 6, 7), (9, 2, 5), (10, 4, 8),
    ];
    let mut state = 0x4d41_5441_5249_5448_u64;
    for case in 0..256 {
        let (rows, inner, columns) = shapes[case % shapes.len()];
        match inner {
            1 => match columns { 1 => dispatch::<1, 1>(case, &mut state, rows), 6 => dispatch::<1, 6>(case, &mut state, rows), 10 => dispatch::<1, 10>(case, &mut state, rows), _ => unreachable!() },
            2 => match columns { 3 => dispatch::<2, 3>(case, &mut state, rows), 4 => dispatch::<2, 4>(case, &mut state, rows), 5 => dispatch::<2, 5>(case, &mut state, rows), _ => unreachable!() },
            3 => match columns { 2 => dispatch::<3, 2>(case, &mut state, rows), 5 => dispatch::<3, 5>(case, &mut state, rows), _ => unreachable!() },
            4 => match columns { 2 => dispatch::<4, 2>(case, &mut state, rows), 5 => dispatch::<4, 5>(case, &mut state, rows), 8 => dispatch::<4, 8>(case, &mut state, rows), _ => unreachable!() },
            5 => dispatch::<5, 3>(case, &mut state, rows),
            6 => dispatch::<6, 7>(case, &mut state, rows),
            7 => match columns { 1 => dispatch::<7, 1>(case, &mut state, rows), 9 => dispatch::<7, 9>(case, &mut state, rows), _ => unreachable!() },
            8 => dispatch::<8, 1>(case, &mut state, rows),
            9 => dispatch::<9, 6>(case, &mut state, rows),
            10 => match columns { 4 => dispatch::<10, 4>(case, &mut state, rows), 10 => dispatch::<10, 10>(case, &mut state, rows), _ => unreachable!() },
            _ => unreachable!(),
        }
    }
}

fn main() {
    std::thread::Builder::new().stack_size(64 * 1024 * 1024).spawn(run)
        .expect("could not start matrix arithmetic reference thread")
        .join().expect("matrix arithmetic reference thread panicked");
}
