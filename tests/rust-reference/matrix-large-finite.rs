use visioncortex::Matrix;

fn bits(matrix: Matrix<8, 8>) -> String {
    matrix.m.iter().flatten()
        .map(|value| format!("{:016x}", value.to_bits()))
        .collect::<Vec<_>>()
        .join(",")
}

fn emit(name: &str, matrix: Matrix<8, 8>) {
    match matrix.inv() {
        Some(inverse) => println!("{name}={}", bits(inverse)),
        None => println!("{name}=none"),
    }
}

fn main() {
    let mut dominant = [[0.0; 8]; 8];
    for row in 0..8 {
        for column in 0..8 {
            dominant[row][column] = if row == column {
                8.0 + row as f64
            } else {
                (((row * 3 + column * 5) % 7) as f64 - 3.0) / 64.0
            };
        }
    }
    emit("diagonally-dominant", Matrix::new(dominant));

    let mut pivoted = [[0.0; 8]; 8];
    pivoted[0][1] = 1.0;
    pivoted[1][0] = 1.0;
    for index in 2..8 { pivoted[index][index] = index as f64 + 1.0; }
    emit("row-pivot", Matrix::new(pivoted));

    let mut triangular = [[0.0; 8]; 8];
    for row in 0..8 {
        triangular[row][row] = row as f64 + 1.0;
        for column in row + 1..8 {
            triangular[row][column] = (row + 2 * column + 1) as f64 / 32.0;
        }
    }
    emit("upper-triangular", Matrix::new(triangular));

    let extreme = [1e-300, 1e300, 1e-200, 1e200, -1e-150, -1e150, 1e-100, 1e100];
    let mut diagonal = [[0.0; 8]; 8];
    for index in 0..8 { diagonal[index][index] = extreme[index]; }
    emit("extreme-finite-diagonal", Matrix::new(diagonal));

    let mut hilbert = [[0.0; 8]; 8];
    for row in 0..8 {
        for column in 0..8 {
            hilbert[row][column] = 1.0 / (row + column + 1) as f64;
        }
    }
    emit("hilbert-8", Matrix::new(hilbert));

    let mut nearly_dependent = [[0.0; 8]; 8];
    for row in 0..8 {
        nearly_dependent[row][row] = 1.0;
        for column in row + 1..8 {
            nearly_dependent[row][column] = (((row * 5 + column * 3) % 7) as f64 - 3.0) / 128.0;
        }
    }
    nearly_dependent[7] = [0.0; 8];
    nearly_dependent[7][6] = 1.0;
    nearly_dependent[7][7] = 1e-12;
    emit("nearly-dependent-rows", Matrix::new(nearly_dependent));
}
