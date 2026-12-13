use visioncortex::Matrix;

fn next(state: &mut u64) -> u64 {
    *state = state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
    *state
}

fn bits<const N: usize>(matrix: &[[f64; N]; N]) -> String {
    matrix.iter().flatten()
        .map(|value| format!("{:016x}", value.to_bits()))
        .collect::<Vec<_>>()
        .join(",")
}

fn emit<const N: usize>(case: usize, state: &mut u64) {
    let mut values = [[0.0; N]; N];
    for row in 0..N {
        for column in 0..N {
            let sample = ((next(state) >> 32) % 63) as i32 - 31;
            values[row][column] = sample as f64 / 256.0;
            if row == column { values[row][column] += N as f64 + 1.0; }
        }
    }

    let shift = (next(state) as usize) % N;
    let original = values;
    for row in 0..N { values[row] = original[(row + shift) % N]; }

    if case % 16 == 0 {
        if N == 1 { values[0][0] = 0.0; }
        else { values[N - 1] = values[N - 2]; }
    } else if case % 16 == 1 && N > 1 {
        values[N - 1] = values[N - 2];
        values[N - 1][N - 1] += 2.0_f64.powi(-40);
    }

    let matrix = Matrix::new(values);
    let inverse = matrix.inv().map(|result| bits(&result.m)).unwrap_or_else(|| "none".to_string());
    println!("case={case:03}|n={N}|input={}|inverse={inverse}", bits(&values));
}

fn run() {
    let mut state = 0x4d41_5452_4958_5631_u64;
    for case in 0..256 {
        match case % 12 + 1 {
            1 => emit::<1>(case, &mut state),
            2 => emit::<2>(case, &mut state),
            3 => emit::<3>(case, &mut state),
            4 => emit::<4>(case, &mut state),
            5 => emit::<5>(case, &mut state),
            6 => emit::<6>(case, &mut state),
            7 => emit::<7>(case, &mut state),
            8 => emit::<8>(case, &mut state),
            9 => emit::<9>(case, &mut state),
            10 => emit::<10>(case, &mut state),
            11 => emit::<11>(case, &mut state),
            12 => emit::<12>(case, &mut state),
            _ => unreachable!(),
        }
    }
}

fn main() {
    std::thread::Builder::new()
        .stack_size(64 * 1024 * 1024)
        .spawn(run)
        .expect("could not start randomized matrix reference thread")
        .join()
        .expect("randomized matrix reference thread panicked");
}
