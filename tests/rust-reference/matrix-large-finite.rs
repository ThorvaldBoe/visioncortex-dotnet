use visioncortex::Matrix;

fn bits<const N: usize>(matrix: Matrix<N, N>) -> String {
    matrix.m.iter().flatten()
        .map(|value| format!("{:016x}", value.to_bits()))
        .collect::<Vec<_>>()
        .join(",")
}

fn emit<const N: usize>(name: &str, matrix: Matrix<N, N>) {
    match matrix.inv() {
        Some(inverse) => println!("{name}={}", bits(inverse)),
        None => println!("{name}=none"),
    }
}

fn run() {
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

    let mut hilbert16 = [[0.0; 16]; 16];
    for row in 0..16 {
        for column in 0..16 {
            hilbert16[row][column] = 1.0 / (row + column + 1) as f64;
        }
    }
    emit("hilbert-16", Matrix::new(hilbert16));

    let mut dominant16 = [[0.0; 16]; 16];
    for row in 0..16 {
        for column in 0..16 {
            dominant16[row][column] = if row == column {
                16.0 + row as f64
            } else {
                (((row * 11 + column * 7) % 17) as f64 - 8.0) / 256.0
            };
        }
    }
    emit("diagonally-dominant-16", Matrix::new(dominant16));

    let mut hilbert24 = [[0.0; 24]; 24];
    for row in 0..24 {
        for column in 0..24 {
            hilbert24[row][column] = 1.0 / (row + column + 1) as f64;
        }
    }
    emit("hilbert-24", Matrix::new(hilbert24));

    let mut dominant32 = [[0.0; 32]; 32];
    for row in 0..32 {
        for column in 0..32 {
            dominant32[row][column] = if row == column {
                32.0 + row as f64
            } else {
                (((row * 13 + column * 17) % 31) as f64 - 15.0) / 512.0
            };
        }
    }
    emit("diagonally-dominant-32", Matrix::new(dominant32));

    let mut dominant48 = [[0.0; 48]; 48];
    for row in 0..48 {
        for column in 0..48 {
            dominant48[row][column] = if row == column {
                48.0 + row as f64
            } else {
                (((row * 17 + column * 23) % 47) as f64 - 23.0) / 1024.0
            };
        }
    }
    emit("diagonally-dominant-48", Matrix::new(dominant48));

    let mut dominant64 = [[0.0; 64]; 64];
    for row in 0..64 {
        for column in 0..64 {
            dominant64[row][column] = if row == column {
                64.0 + row as f64
            } else {
                (((row * 19 + column * 29) % 61) as f64 - 30.0) / 2048.0
            };
        }
    }
    emit("diagonally-dominant-64", Matrix::new(dominant64));

    let mut dominant96 = [[0.0; 96]; 96];
    for row in 0..96 {
        for column in 0..96 {
            dominant96[row][column] = if row == column {
                96.0 + row as f64
            } else {
                (((row * 23 + column * 31) % 89) as f64 - 44.0) / 4096.0
            };
        }
    }
    emit("diagonally-dominant-96", Matrix::new(dominant96));

    let mut dominant128 = [[0.0; 128]; 128];
    for row in 0..128 {
        for column in 0..128 {
            dominant128[row][column] = if row == column {
                128.0 + row as f64
            } else {
                (((row * 29 + column * 37) % 127) as f64 - 63.0) / 8192.0
            };
        }
    }
    emit("diagonally-dominant-128", Matrix::new(dominant128));

    let mut dominant192 = [[0.0; 192]; 192];
    for row in 0..192 {
        for column in 0..192 {
            dominant192[row][column] = if row == column {
                192.0 + row as f64
            } else {
                (((row * 43 + column * 59) % 191) as f64 - 95.0) / 8192.0
            };
        }
    }
    emit("diagonally-dominant-192", Matrix::new(dominant192));

    let mut dominant256 = [[0.0; 256]; 256];
    for row in 0..256 {
        for column in 0..256 {
            dominant256[row][column] = if row == column {
                256.0 + row as f64
            } else {
                (((row * 47 + column * 61) % 251) as f64 - 125.0) / 16384.0
            };
        }
    }
    emit("diagonally-dominant-256", Matrix::new(dominant256));

    let mut dominant512 = [[0.0; 512]; 512];
    for row in 0..512 {
        for column in 0..512 {
            dominant512[row][column] = if row == column {
                512.0 + row as f64
            } else {
                (((row * 83 + column * 109) % 509) as f64 - 254.0) / 32768.0
            };
        }
    }
    emit("diagonally-dominant-512", Matrix::new(dominant512));

    let mut dominant513 = [[0.0; 513]; 513];
    for row in 0..513 {
        for column in 0..513 {
            dominant513[row][column] = if row == column {
                513.0 + row as f64
            } else {
                (((row * 89 + column * 113) % 511) as f64 - 255.0) / 65536.0
            };
        }
    }
    emit("diagonally-dominant-513", Matrix::new(dominant513));

    let mut dominant600 = [[0.0; 600]; 600];
    for row in 0..600 {
        for column in 0..600 {
            dominant600[row][column] = if row == column {
                600.0 + row as f64
            } else {
                (((row * 97 + column * 127) % 599) as f64 - 299.0) / 131072.0
            };
        }
    }
    emit("diagonally-dominant-600", Matrix::new(dominant600));

    let mut dominant608 = [[0.0; 608]; 608];
    for row in 0..608 {
        for column in 0..608 {
            dominant608[row][column] = if row == column {
                608.0 + row as f64
            } else {
                (((row * 101 + column * 131) % 607) as f64 - 303.0) / 262144.0
            };
        }
    }
    emit("diagonally-dominant-608", Matrix::new(dominant608));

    let mut dominant768 = [[0.0; 768]; 768];
    for row in 0..768 {
        for column in 0..768 {
            dominant768[row][column] = if row == column {
                768.0 + row as f64
            } else {
                (((row * 113 + column * 139) % 761) as f64 - 380.0) / 524288.0
            };
        }
    }
    emit("diagonally-dominant-768", Matrix::new(dominant768));

    let mut dominant1024 = [[0.0; 1024]; 1024];
    for row in 0..1024 {
        for column in 0..1024 {
            dominant1024[row][column] = if row == column {
                1024.0 + row as f64
            } else {
                (((row * 127 + column * 151) % 1021) as f64 - 510.0) / 1048576.0
            };
        }
    }
    emit("diagonally-dominant-1024", Matrix::new(dominant1024));
}

fn main() {
    std::thread::Builder::new()
        .stack_size(512 * 1024 * 1024)
        .spawn(run)
        .expect("could not start large-matrix reference thread")
        .join()
        .expect("large-matrix reference thread panicked");
}
