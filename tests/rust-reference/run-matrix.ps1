$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\matrix'
$sourceFile = Join-Path $targetRoot 'matrix.rs'
$wrapperFile = Join-Path $targetRoot 'matrix_reference.rs'
$testExecutable = Join-Path $targetRoot 'matrix-tests.exe'
$releaseTestExecutable = Join-Path $targetRoot 'matrix-tests-release.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/numeric/matrix.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read matrix.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
#![allow(dead_code)]

#[path = "matrix.rs"]
mod matrix;
use matrix::Matrix;

#[test]
fn vector_and_matrix_products_match_pinned_operation_order() {
    assert_eq!(Matrix::<1, 4>::dot_vv(&[1.0, 2.0, 3.0, 4.0], &[5.0, 6.0, 7.0, 8.0]), 70.0);
    assert_eq!(Matrix::<1, 3>::dot_vv(&[1.0, 2.0, 3.0], &[2.0, 3.0, 4.0]), 20.0);
    assert_eq!(Matrix::<1, 1>::dot_vv(&[3.0], &[7.0]), 21.0);

    let a = Matrix::<2, 3>::new([[1.0, 2.0, 3.0], [4.0, 5.0, 6.0]]);
    assert_eq!(a.dot_mv(&[7.0, 8.0, 9.0]), [50.0, 122.0]);
    let b = Matrix::<3, 2>::new([[7.0, 8.0], [9.0, 10.0], [11.0, 12.0]]);
    assert_eq!(a.dot_mm_small(&b).m, [[58.0, 64.0], [139.0, 154.0]]);
    assert_eq!(Matrix::<2, 3>::default().m, [[0.0; 3]; 2]);
}

#[test]
fn inverse_matches_pivot_and_degenerate_cases() {
    let pivot = Matrix::<2, 2>::new([[0.0, 2.0], [1.0, 3.0]]).inv().unwrap();
    assert_eq!(pivot.m, [[-1.5, 1.0], [0.5, 0.0]]);
    assert!(Matrix::<2, 2>::new([[0.0, 1.0], [0.0, 2.0]]).inv().is_none());
    assert_eq!(Matrix::<1, 1>::new([[-4.0]]).inv().unwrap().m, [[-0.25]]);
    assert_eq!(Matrix::<0, 0>::identity().inv().unwrap().dim(), [0, 0]);
}

#[test]
fn inverse_nonfinite_inputs_and_equal_pivot_ties_match_the_pinned_source() {
    let tied = Matrix::<2, 2>::new([[1.0, 2.0], [1.0, -1.0]]).inv().unwrap();
    println!("tie={:016x},{:016x},{:016x},{:016x}", tied.m[0][0].to_bits(), tied.m[0][1].to_bits(), tied.m[1][0].to_bits(), tied.m[1][1].to_bits());
    assert_eq!([tied.m[0][0].to_bits(), tied.m[0][1].to_bits(), tied.m[1][0].to_bits(), tied.m[1][1].to_bits()], [0x3fd5555555555556, 0x3fe5555555555555, 0x3fd5555555555555, 0xbfd5555555555555]);
    let nan = Matrix::<1, 1>::new([[f64::NAN]]).inv().unwrap();
    println!("nan={:016x}", nan.m[0][0].to_bits());
    assert_eq!(nan.m[0][0].to_bits(), 0x7ff8000000000000);
    let payload_nan = Matrix::<1, 1>::new([[f64::from_bits(0xfff8000000000001)]]).inv().unwrap();
    println!("payload_nan={:016x}", payload_nan.m[0][0].to_bits());
    assert_eq!(payload_nan.m[0][0].to_bits(), 0xfff8000000000001);
    let infinity = Matrix::<1, 1>::new([[f64::INFINITY]]).inv().unwrap();
    println!("infinity={:016x}", infinity.m[0][0].to_bits());
    assert_eq!(infinity.m[0][0].to_bits(), 0);
}

#[test]
fn rust_debug_float_exponent_thresholds_are_pinned() {
    let values = [1e-6_f64, 1e-5, 1e-4, 1e15, 1e16, 1e17];
    let output = format!("{:?}", values);
    println!("float_debug={output}");
    assert_eq!(output, "[1e-6, 1e-5, 0.0001, 1000000000000000.0, 1e16, 1e17]");
}

#[test]
fn zero_inner_dimension_failure_behavior_is_pinned() {
    use std::panic::{catch_unwind, AssertUnwindSafe};
    let matrix = Matrix::<2, 0>::default();
    assert!(catch_unwind(AssertUnwindSafe(|| matrix.dot_mv(&[]))).is_err());
    let right = Matrix::<0, 2>::default();
    assert!(catch_unwind(AssertUnwindSafe(|| matrix.dot_mm_small(&right))).is_err());
    assert!(catch_unwind(AssertUnwindSafe(|| Matrix::<1, 0>::dot_vv(&[], &[]))).is_err());
}

#[test]
fn zero_output_dimensions_match_const_generic_matrix_behavior() {
    use std::panic::{catch_unwind, AssertUnwindSafe};
    let no_rows = Matrix::<0, 3>::default();
    assert_eq!(no_rows.dot_mv(&[1.0, 2.0, 3.0]), []);
    assert_eq!(no_rows.dot_mm_small(&Matrix::<3, 2>::default()).dim(), [0, 2]);

    let no_columns = Matrix::<2, 3>::default().dot_mm_small(&Matrix::<3, 0>::default());
    assert_eq!(no_columns.dim(), [2, 0]);
    assert_eq!(no_columns.m, [[], []]);

    assert!(catch_unwind(AssertUnwindSafe(|| Matrix::<2, 0>::default()
        .dot_mm_small(&Matrix::<0, 2>::default()))).is_err());
}

#[test]
fn inverse_nonfinite_pivot_interactions_match_exact_bits() {
    fn emit(name: &str, matrix: Matrix<2, 2>) {
        match matrix.inv() {
            None => println!("{name}=none"),
            Some(result) => println!("{name}={:016x},{:016x},{:016x},{:016x}",
                result.m[0][0].to_bits(), result.m[0][1].to_bits(),
                result.m[1][0].to_bits(), result.m[1][1].to_bits()),
        }
    }

    emit("nan-first-pivot", Matrix::new([[f64::NAN, 1.0], [0.0, 1.0]]));
    emit("nan-second-row", Matrix::new([[1.0, 2.0], [f64::from_bits(0xfff8000000000001), 3.0]]));
    emit("infinite-diagonal", Matrix::new([[f64::INFINITY, 1.0], [1.0, 2.0]]));
    emit("infinite-off-diagonal", Matrix::new([[1.0, f64::INFINITY], [0.0, 1.0]]));
    emit("negative-zero-pivot", Matrix::new([[-0.0, 0.0], [0.0, 1.0]]));
    emit("subnormal-diagonal", Matrix::new([[f64::from_bits(1), 0.0], [0.0, f64::from_bits(1)]]));
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned matrix tests' }
& $testExecutable --nocapture
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex matrix tests failed' }

rustc --edition=2018 --test -C opt-level=3 -C overflow-checks=off $wrapperFile -o $releaseTestExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the optimized pinned matrix tests' }
& $releaseTestExecutable --nocapture
if ($LASTEXITCODE -ne 0) { throw 'Optimized pinned VisionCortex matrix tests failed' }
