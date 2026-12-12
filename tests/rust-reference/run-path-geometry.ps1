$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\path-geometry'
$sourceFile = Join-Path $targetRoot 'util.rs'
$wrapperFile = Join-Path $targetRoot 'path_geometry_reference.rs'
$testExecutable = Join-Path $targetRoot 'path-geometry-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/path/util.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read path/util.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
#![allow(dead_code)]

#[derive(Clone, Copy)]
pub struct Point2<T> { pub x: T, pub y: T }

#[derive(Clone, Copy, Debug, PartialEq)]
pub struct PointF64 { pub x: f64, pub y: f64 }
impl PointF64 { pub fn new(x: f64, y: f64) -> Self { Self { x, y } } }

#[derive(Clone, Copy)]
pub struct PointI32 { pub x: i32, pub y: i32 }

#[path = "util.rs"]
mod util;

#[cfg(test)]
mod edge_tests {
    use crate::{PointF64, util};

    #[test]
    fn nonfinite_coordinates_and_negligible_boundary_match_pinned_behavior() {
        let exact_epsilon = util::find_intersection(
            &PointF64::new(0.0, 0.0), &PointF64::new(1.0, 0.0),
            &PointF64::new(0.0, 0.0), &PointF64::new(1.0, 1e-7));
        assert!(exact_epsilon.is_some());
        assert_eq!(exact_epsilon.unwrap().1.mua, 0.0);

        let below_epsilon = util::find_intersection(
            &PointF64::new(0.0, 0.0), &PointF64::new(1.0, 0.0),
            &PointF64::new(0.0, 0.0), &PointF64::new(1.0, 0.999e-7));
        let (_, intersection) = below_epsilon.unwrap();
        assert!(intersection.coincide());

        let nonfinite = util::find_intersection(
            &PointF64::new(f64::NAN, 0.0), &PointF64::new(1.0, 0.0),
            &PointF64::new(0.0, 1.0), &PointF64::new(1.0, 1.0));
        let (point, intersection) = nonfinite.unwrap();
        assert!(point.x.is_nan());
        assert!(intersection.mua.is_nan() && intersection.mub.is_nan());

        let infinite = util::find_intersection(
            &PointF64::new(f64::INFINITY, 0.0), &PointF64::new(1.0, 0.0),
            &PointF64::new(0.0, 1.0), &PointF64::new(1.0, 1.0));
        let (point, intersection) = infinite.unwrap();
        assert!(point.x.is_nan() && point.y.is_nan());
        assert!(intersection.mua.is_nan() && intersection.mub.is_nan());

        let maximum = f64::MAX;
        let degenerate = util::find_intersection(
            &PointF64::new(maximum, maximum), &PointF64::new(maximum, maximum),
            &PointF64::new(maximum, maximum), &PointF64::new(maximum, maximum)).unwrap();
        assert!(degenerate.0.x.is_infinite() && degenerate.0.y.is_infinite());
        assert!(degenerate.1.coincide());

        let signed_zero = util::find_intersection(
            &PointF64::new(-0.0, -0.0), &PointF64::new(-0.0, -0.0),
            &PointF64::new(0.0, 0.0), &PointF64::new(0.0, 0.0)).unwrap();
        assert!(signed_zero.0.x.is_sign_negative() && signed_zero.0.y.is_sign_negative());
        assert!(signed_zero.1.coincide());

        assert!(!util::Intersection { mua: -1e-3, mub: 1.001 }.outside());
        assert!(util::Intersection { mua: -1.0001e-3, mub: 0.5 }.outside());
    }
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 -A deprecated --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned path-geometry tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex path-geometry tests failed' }
