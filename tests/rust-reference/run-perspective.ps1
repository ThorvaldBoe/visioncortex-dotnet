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
    #[test] fn extreme_finite_coordinates_pin_coefficient_and_transform_bits() {
        let unit=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let large=[PointF64::new(0.0,0.0),PointF64::new(1e150,0.0),PointF64::new(1e150,1e150),PointF64::new(0.0,1e150)];
        let translated=[PointF64::new(1e150,1e150),PointF64::new(1e150+1e140,1e150),PointF64::new(1e150+1e140,1e150+1e140),PointF64::new(1e150,1e150+1e140)];
        for (name, source, destination, point) in [
            ("large-source", large, unit, PointF64::new(5e149,5e149)),
            ("translated-source", translated, unit, PointF64::new(1e150+5e139,1e150+5e139)),
            ("large-destination", unit, large, PointF64::new(0.5,0.5)),
        ] {
            let t=PerspectiveTransform::from_point_f64(&source,&destination);
            let q=t.transform(point);
            println!("{name}|{}|{:016x}|{:016x}",t.print_coeffs(),q.x.to_bits(),q.y.to_bits());
        }

        let destination_skinny=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1e-14),PointF64::new(0.0,1e-14)];
        let source_skewed=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(2.0,1e-13),PointF64::new(0.0,1e-13)];
        let translated_destination=[PointF64::new(1e150,1e150),PointF64::new(1e150+1e140,1e150),PointF64::new(1e150+1e140,1e150+1e140),PointF64::new(1e150,1e150+1e140)];
        for (name, source, destination, point, coeffs, expected_bits) in [
            ("destination-near-singular", unit, destination_skinny, PointF64::new(0.5,0.5), "[2199023255552.0, 0.0, -0.0, -0.0, 0.015625, -0.0078125, 2199023255552.0, 0.0]", [0x3fefffffffffe000, 0x0000000000000000]),
            ("source-near-collinear", source_skewed, unit, PointF64::new(0.5,5e-14), "[1.0, -0.00390625, -0.0, 0.0, 19999999999999.99, -0.0, 0.0, 9999999999999.992]", [0x3fd5555555555554, 0x3fe5555555555554]),
            ("translated-destination", unit, translated_destination, PointF64::new(0.5,0.5), "[-1.7800753145277586e151, 2.8000004233409053e151, 9.999999999999998e149, -3.380072987321497e151, 2.4000103029959602e151, 1.0000000007497943e150, -4.5451206419, 19.5515976431]", [0x5f0c0cc4b2f0a9f7, 0xdf01efa244ba63c5]),
        ] {
            let t=PerspectiveTransform::from_point_f64(&source,&destination);
            let q=t.transform(point);
            assert_eq!(t.print_coeffs(), coeffs);
            assert_eq!([q.x.to_bits(),q.y.to_bits()], expected_bits);
            println!("{name}|{}|{:016x}|{:016x}",t.print_coeffs(),q.x.to_bits(),q.y.to_bits());
        }
    }
    #[test] fn degenerate_quadrilaterals_print_complete_pinned_outputs() {
        let unit=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let collinear=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(2.0,0.0),PointF64::new(3.0,0.0)];
        let repeated=[PointF64::new(0.0,0.0),PointF64::new(0.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let skinny=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1e-12),PointF64::new(0.0,1e-12)];
        let near_singular_14=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1e-14),PointF64::new(0.0,1e-14)];
        let near_singular_15=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1e-15),PointF64::new(0.0,1e-15)];
        let near_singular_16=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1e-16),PointF64::new(0.0,1e-16)];
        for (name, source) in [("collinear", collinear), ("repeated", repeated), ("skinny", skinny), ("near-singular-1e-14", near_singular_14), ("near-singular-1e-15", near_singular_15), ("near-singular-1e-16", near_singular_16)] {
            let transform=PerspectiveTransform::from_point_f64(&source,&unit);
            let point=transform.transform(PointF64::new(0.5,0.5));
            println!("{name}|{}|{:?}|{:?}|{:016x}|{:016x}", transform.print_coeffs(), point.x, point.y, point.x.to_bits(), point.y.to_bits());
        }
        let cases = [
            (near_singular_14, "[1.0, -0.03125, 0.0, -0.0, 100000000000000.13, 0.0, -0.0, 0.0625]", 0x3fde0f83e0f83e10, 0x42c60c6115e0f846),
            (near_singular_15, "[1.0, 0.25, 0.0, -0.0, 1000000000000001.0, -0.0, 0.0, 0.0]", 0x3fe4000000000000, 0x42fc6bf526340008),
            (near_singular_16, "[1.0, 0.0, -0.0, 0.0, 1.0000000000000008e16, 0.0, 0.0, 2.0]", 0x3fd0000000000000, 0x4321c37937e08004),
        ];
        for (source, coeffs, x_bits, y_bits) in cases {
            let transform=PerspectiveTransform::from_point_f64(&source,&unit);
            assert_eq!(transform.print_coeffs(), coeffs);
            let point=transform.transform(PointF64::new(0.5,0.5));
            assert_eq!([point.x.to_bits(), point.y.to_bits()], [x_bits, y_bits]);
        }
        let tiny_source=[PointF64::new(0.0,0.0),PointF64::new(1e-150,0.0),PointF64::new(1e-150,1e-150),PointF64::new(0.0,1e-150)];
        let transform=PerspectiveTransform::from_point_f64(&tiny_source,&unit);
        let point=transform.transform(PointF64::new(5e-151,5e-151));
        println!("tiny-source|{}|{:016x}|{:016x}",transform.print_coeffs(),point.x.to_bits(),point.y.to_bits());
    }
    #[test] fn near_zero_projective_denominators_pin_exact_outputs() {
        let source=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let g=-0.4999995;
        let d1=1.0+g;
        let d2=1.0+2.0*g;
        let destination=[PointF64::new(0.0,0.0),PointF64::new(1.0/d1,0.0),PointF64::new(1.0/d2,1.0/d2),PointF64::new(0.0,1.0/d1)];
        let transform=PerspectiveTransform::from_point_f64(&source,&destination);
        let expected="[1.0009667585, -0.0002371039, -0.0001288299, 0.000296341, 0.9999676551, 0.000201075, -0.4996621955, -0.500304362]";
        assert_eq!(transform.print_coeffs(), expected);
        for (name, point) in [("near-zero-positive",PointF64::new(1.0,1.0)),("near-zero-negative",PointF64::new(1.0001,1.0001))] {
            let result=transform.transform(point);
            if name=="near-zero-positive" { assert_eq!([result.x.to_bits(),result.y.to_bits()],[0x40dd380257ffbf9e,0x40dd36fe8c33dc38]); }
            if name=="near-zero-negative" { assert_eq!([result.x.to_bits(),result.y.to_bits()],[0xc0cd5df1ca6aa0bc,0xc0cd5cec9d145cde]); }
            println!("{name}|{}|{:016x}|{:016x}",transform.print_coeffs(),result.x.to_bits(),result.y.to_bits());
            let inverse=transform.transform_inverse(result);
            if name=="near-zero-positive" { assert_eq!([inverse.x.to_bits(),inverse.y.to_bits()],[0x3ff0002522ca5dfe,0x3fefff2dbdd9b7d8]); }
            if name=="near-zero-negative" { assert_eq!([inverse.x.to_bits(),inverse.y.to_bits()],[0x3ff0008df45a2fe1,0x3fefffff46ce42cb]); }
            println!("{name}-inverse|{:016x}|{:016x}",inverse.x.to_bits(),inverse.y.to_bits());
        }
    }
    #[test] fn exact_projective_horizon_pins_ieee_outputs() {
        let source=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let destination=[PointF64::new(0.0,0.0),PointF64::new(4.0/3.0,0.0),PointF64::new(4.0/3.0,4.0/3.0),PointF64::new(0.0,1.0)];
        let transform=PerspectiveTransform::from_point_f64(&source,&destination);
        println!("exact-horizon-coeffs|{}",transform.print_coeffs());
        for (name,point) in [("before",PointF64::new(4.0-f64::EPSILON*8.0,0.25)),("at",PointF64::new(4.0,0.25)),("after",PointF64::new(4.0+f64::EPSILON*8.0,0.25))] {
            let result=transform.transform(point);
            println!("exact-horizon-{name}|{:016x}|{:016x}",result.x.to_bits(),result.y.to_bits());
            let inverse=transform.transform_inverse(result);
            println!("exact-horizon-{name}-inverse|{:016x}|{:016x}",inverse.x.to_bits(),inverse.y.to_bits());
        }
        for (name,point) in [("before",PointF64::new(-4.0-f64::EPSILON*8.0,0.25)),("at",PointF64::new(-4.0,0.25)),("after",PointF64::new(-4.0+f64::EPSILON*8.0,0.25))] {
            let result=transform.transform_inverse(point);
            println!("inverse-horizon-{name}|{:016x}|{:016x}",result.x.to_bits(),result.y.to_bits());
        }
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned perspective tests' }
& $testExecutable --nocapture
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex perspective tests failed' }
