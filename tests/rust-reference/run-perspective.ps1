$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\perspective'
$matrixFile = Join-Path $targetRoot 'matrix.rs'
$perspectiveFile = Join-Path $targetRoot 'perspective.rs'
$wrapperFile = Join-Path $targetRoot 'perspective_reference.rs'
$testExecutable = Join-Path $targetRoot 'perspective-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) { throw "VisionCortex full clone not found at $sourceRepo" }
New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$matrix = git -C $sourceRepo show "${baseline}:src/numeric/matrix.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read matrix.rs from VisionCortex $baseline" }
$perspective = git -C $sourceRepo show "${baseline}:src/numeric/perspective.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read perspective.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $matrixFile -Value $matrix -Encoding utf8
Set-Content -LiteralPath $perspectiveFile -Value $perspective -Encoding utf8
$matrixInclude = $matrixFile.Replace('\', '/')
$perspectiveInclude = $perspectiveFile.Replace('\', '/')

@"
#![allow(dead_code)]
#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct PointF64 { pub x: f64, pub y: f64 }
impl PointF64 { pub fn new(x:f64,y:f64)->Self { Self{x,y} } }
mod numeric {
    pub mod matrix { include!(r#"$matrixInclude"#); }
    pub use matrix::Matrix;
    pub mod perspective { include!(r#"$perspectiveInclude"#); }
}
#[cfg(test)] mod tests {
    use crate::{PointF64, numeric::perspective::PerspectiveTransform};
    #[test] fn identity_quad_pins_full_coefficients_and_corner_outputs() {
        let corners=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let t=PerspectiveTransform::from_point_f64(&corners,&corners);
        assert_eq!(t.print_coeffs(), "[1.0, 0.0, -0.0, 0.0, 1.0, 0.0, 0.0, 0.0]");
        for p in corners { let q=t.transform(p); assert!((q.x-p.x).abs()<1e-9); assert!((q.y-p.y).abs()<1e-9); }
    }
    #[test] fn skewed_quad_prints_full_coefficients_for_dotnet_fixture() {
        let src=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let dst=[PointF64::new(2.0,3.0),PointF64::new(5.0,4.0),PointF64::new(4.0,8.0),PointF64::new(1.0,6.0)];
        let t=PerspectiveTransform::from_point_f64(&src,&dst);
        assert_eq!(t.print_coeffs(), "[1.9285714286, -1.0714285714, 2.0, 0.1428571429, 2.5714285714, 3.0, -0.2142857143, -0.0714285714]");
        for (p,want) in src.iter().zip(dst) { let q=t.transform(*p); assert!((q.x-want.x).abs()<1e-9); assert!((q.y-want.y).abs()<1e-9); }
    }
    #[test] fn singular_and_default_coefficients_pin_fallbacks() {
        let zero=[0.0;8];
        assert_eq!(PerspectiveTransform::new(zero,zero).print_coeffs(), "[1.0, 0.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0]");
        assert_eq!(PerspectiveTransform::default().print_coeffs(), "[0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0, 0.0]");
    }
    #[test] fn nonfinite_coefficients_propagate_without_panicking() {
        let src=[f64::NAN,0.0,1.0,0.0,1.0,1.0,0.0,1.0];
        let dst=[0.0,0.0,1.0,0.0,1.0,1.0,0.0,1.0];
        let t=PerspectiveTransform::new(src,dst);
        assert!(t.print_coeffs().contains("NaN"));
        let q=t.transform(PointF64::new(0.5,0.5));
        assert!(q.x.is_nan() || q.y.is_nan());
    }
    #[test] fn degenerate_quadrilaterals_print_complete_pinned_outputs() {
        let unit=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let collinear=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(2.0,0.0),PointF64::new(3.0,0.0)];
        let repeated=[PointF64::new(0.0,0.0),PointF64::new(0.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let skinny=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1e-12),PointF64::new(0.0,1e-12)];
        for (name, source) in [("collinear", collinear), ("repeated", repeated), ("skinny", skinny)] {
            let transform=PerspectiveTransform::from_point_f64(&source,&unit);
            let point=transform.transform(PointF64::new(0.5,0.5));
            println!("{name}|{}|{:?}|{:?}|{:016x}|{:016x}", transform.print_coeffs(), point.x, point.y, point.x.to_bits(), point.y.to_bits());
        }
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned perspective tests' }
& $testExecutable --nocapture
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex perspective tests failed' }
