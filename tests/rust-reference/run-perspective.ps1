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
    #[test] fn overflow_boundary_denominator_cancellation_is_pinned() {
        let source=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let destination=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(2.0,1.0),PointF64::new(0.0,2.0)];
        let transform=PerspectiveTransform::from_point_f64(&source,&destination);
        let encode=|value:f64| if value.is_nan() { "nan".to_owned() } else { format!("{:016x}",value.to_bits()) };
        let points=[PointF64::new(f64::MAX,-f64::MAX),PointF64::new(f64::MAX,f64::MAX),PointF64::new(-f64::MAX,f64::MAX),PointF64::new(-f64::MAX,-f64::MAX)];
        for (index,point) in points.iter().enumerate() {
            let result=transform.transform(*point);
            println!("overflow-cancel-{index:02}|coeffs={}|point={}|forward={},{}",transform.print_coeffs(),point_bits(*point),encode(result.x),encode(result.y));
        }
    }
    #[test] fn overflow_coefficient_variants_pin_maximum_coordinate_cancellation() {
        let source=[PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,1.0)];
        let destinations=[
            [PointF64::new(0.0,0.0),PointF64::new(2.0,0.0),PointF64::new(2.0,1.0),PointF64::new(0.0,2.0)],
            [PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(2.0,2.0),PointF64::new(0.0,2.0)],
            [PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,2.0),PointF64::new(0.0,1.0)],
            [PointF64::new(-3.0,2.0),PointF64::new(7.0,-4.0),PointF64::new(5.0,9.0),PointF64::new(-2.0,11.0)],
            [PointF64::new(0.0,0.0),PointF64::new(1.0,0.0),PointF64::new(1.0,1.0),PointF64::new(0.0,0.0000001)],
            [PointF64::new(0.0,0.0),PointF64::new(4.0,1.0),PointF64::new(3.0,5.0),PointF64::new(-1.0,3.0)],
        ];
        let points=[PointF64::new(f64::MAX,-f64::MAX),PointF64::new(f64::MAX,f64::MAX),PointF64::new(-f64::MAX,f64::MAX),PointF64::new(-f64::MAX,-f64::MAX)];
        let encode=|value:f64| if value.is_nan() { "nan".to_owned() } else { format!("{:016x}",value.to_bits()) };
        for (case,destination) in destinations.iter().enumerate() {
            let transform=PerspectiveTransform::from_point_f64(&source,destination);
            for (index,point) in points.iter().enumerate() {
                let forward=transform.transform(*point);
                let inverse=transform.transform_inverse(*point);
                println!("overflow-coeff-cancel-{case:02}-{index:02}|coeffs={}|point={}|forward={},{}|inverse={},{}",
                    transform.print_coeffs(),point_bits(*point),encode(forward.x),encode(forward.y),encode(inverse.x),encode(inverse.y));
            }
        }
    }
    #[test] fn translated_projective_horizons_pin_full_bits() {
        let scenarios = [
            ("origin", 0.0, 0.0, 1.0, 0.0, 0.0, 1.0, 2f64.powi(-32)),
            ("source-2p20", 2f64.powi(20), -2f64.powi(20), 16.0, 0.0, 0.0, 1.0, 2f64.powi(-32)),
            ("source-2p32", 2f64.powi(32), -2f64.powi(32), 2f64.powi(16), 0.0, 0.0, 1.0, 2f64.powi(-32)),
            ("source-dest-2p40", 2f64.powi(40), -2f64.powi(40), 2f64.powi(24), 2f64.powi(20), -2f64.powi(20), 2f64.powi(8), 2f64.powi(-32)),
            ("negative-source-large-dest", -2f64.powi(40), 2f64.powi(40), 2f64.powi(24), 2f64.powi(40), -2f64.powi(40), 2f64.powi(24), 2f64.powi(-32)),
            ("source-dest-2p52", 2f64.powi(52), -2f64.powi(52), 16.0, 2f64.powi(52), -2f64.powi(52), 16.0, 1.0/16.0),
            ("negative-source-dest-2p52", -2f64.powi(52), 2f64.powi(52), 16.0, -2f64.powi(52), 2f64.powi(52), 16.0, 1.0/16.0),
            ("source-dest-2p53", 2f64.powi(53), -2f64.powi(53), 64.0, 2f64.powi(53), -2f64.powi(53), 64.0, 1.0/32.0),
            ("negative-source-dest-2p53", -2f64.powi(53), 2f64.powi(53), 64.0, -2f64.powi(53), 2f64.powi(53), 64.0, 1.0/32.0),
            ("source-dest-2p54", 2f64.powi(54), -2f64.powi(54), 128.0, 2f64.powi(54), -2f64.powi(54), 128.0, 1.0/64.0),
            ("negative-source-dest-2p54", -2f64.powi(54), 2f64.powi(54), 128.0, -2f64.powi(54), 2f64.powi(54), 128.0, 1.0/64.0),
            ("source-dest-2p60", 2f64.powi(60), -2f64.powi(60), 2f64.powi(12), 2f64.powi(60), -2f64.powi(60), 2f64.powi(12), 1.0/16.0),
            ("negative-source-dest-2p60", -2f64.powi(60), 2f64.powi(60), 2f64.powi(12), -2f64.powi(60), 2f64.powi(60), 2f64.powi(12), 1.0/16.0),
            ("source-dest-2p62", 2f64.powi(62), -2f64.powi(62), 2f64.powi(14), 2f64.powi(62), -2f64.powi(62), 2f64.powi(14), 1.0/16.0),
            ("negative-source-dest-2p62", -2f64.powi(62), 2f64.powi(62), 2f64.powi(14), -2f64.powi(62), 2f64.powi(62), 2f64.powi(14), 1.0/16.0),
            ("source-dest-2p63", 2f64.powi(63), -2f64.powi(63), 2f64.powi(15), 2f64.powi(63), -2f64.powi(63), 2f64.powi(15), 1.0/16.0),
            ("negative-source-dest-2p63", -2f64.powi(63), 2f64.powi(63), 2f64.powi(15), -2f64.powi(63), 2f64.powi(63), 2f64.powi(15), 1.0/16.0),
            ("source-dest-2p100", 2f64.powi(100), -2f64.powi(100), 2f64.powi(48), 2f64.powi(100), -2f64.powi(100), 2f64.powi(48), 1.0),
            ("negative-source-dest-2p100", -2f64.powi(100), 2f64.powi(100), 2f64.powi(48), -2f64.powi(100), 2f64.powi(100), 2f64.powi(48), 1.0),
            ("source-dest-2p200", 2f64.powi(200), -2f64.powi(200), 2f64.powi(148), 2f64.powi(200), -2f64.powi(200), 2f64.powi(148), 1.0),
            ("negative-source-dest-2p200", -2f64.powi(200), 2f64.powi(200), 2f64.powi(148), -2f64.powi(200), 2f64.powi(200), 2f64.powi(148), 1.0),
            ("source-2p100-dest-2p200", 2f64.powi(100), -2f64.powi(100), 2f64.powi(48), 2f64.powi(200), -2f64.powi(200), 2f64.powi(148), 1.0),
            ("source-2p200-dest-2p100", 2f64.powi(200), -2f64.powi(200), 2f64.powi(148), 2f64.powi(100), -2f64.powi(100), 2f64.powi(48), 1.0),
            ("source-dest-2p500", 2f64.powi(500), -2f64.powi(500), 2f64.powi(448), 2f64.powi(500), -2f64.powi(500), 2f64.powi(448), 1.0),
            ("negative-source-dest-2p500", -2f64.powi(500), 2f64.powi(500), 2f64.powi(448), -2f64.powi(500), 2f64.powi(500), 2f64.powi(448), 1.0),
            ("source-dest-2p900", 2f64.powi(900), -2f64.powi(900), 2f64.powi(848), 2f64.powi(900), -2f64.powi(900), 2f64.powi(848), 1.0),
            ("source-2p500-dest-2p900", 2f64.powi(500), -2f64.powi(500), 2f64.powi(448), 2f64.powi(900), -2f64.powi(900), 2f64.powi(848), 1.0),
            ("source-2p900-dest-2p500", 2f64.powi(900), -2f64.powi(900), 2f64.powi(848), 2f64.powi(500), -2f64.powi(500), 2f64.powi(448), 1.0),
            ("source-dest-2p1000", 2f64.powi(1000), -2f64.powi(1000), 2f64.powi(948), 2f64.powi(1000), -2f64.powi(1000), 2f64.powi(948), 1.0),
            ("negative-source-dest-2p1000", -2f64.powi(1000), 2f64.powi(1000), 2f64.powi(948), -2f64.powi(1000), 2f64.powi(1000), 2f64.powi(948), 1.0),
            ("source-unit-dest-subnormal", 0.0, 0.0, 1.0, 0.0, 0.0, 2f64.powi(-1070), 1.0/16.0),
            ("source-subnormal-dest-unit", 0.0, 0.0, 2f64.powi(-1070), 0.0, 0.0, 1.0, 1.0/16.0),
            ("source-dest-2p1020", 2f64.powi(1020), -2f64.powi(1020), 2f64.powi(968), 2f64.powi(1020), -2f64.powi(1020), 2f64.powi(968), 1.0),
            ("negative-source-dest-2p1020", -2f64.powi(1020), 2f64.powi(1020), 2f64.powi(968), -2f64.powi(1020), 2f64.powi(1020), 2f64.powi(968), 1.0),
            ("source-2p900-dest-2p1020", 2f64.powi(900), -2f64.powi(900), 2f64.powi(848), 2f64.powi(1020), -2f64.powi(1020), 2f64.powi(968), 1.0),
            ("source-2p1020-dest-2p900", 2f64.powi(1020), -2f64.powi(1020), 2f64.powi(968), 2f64.powi(900), -2f64.powi(900), 2f64.powi(848), 1.0),
            ("source-dest-near-f64-max", f64::MAX * 0.75, -f64::MAX * 0.75, 2f64.powi(970), f64::MAX * 0.75, -f64::MAX * 0.75, 2f64.powi(970), 1.0),
            ("negative-source-dest-near-f64-max", -f64::MAX * 0.75, f64::MAX * 0.75, 2f64.powi(970), -f64::MAX * 0.75, f64::MAX * 0.75, 2f64.powi(970), 1.0),
            ("source-dest-f64-max", f64::MAX, -f64::MAX, 2f64.powi(971), f64::MAX, -f64::MAX, 2f64.powi(971), 1.0),
            ("negative-source-dest-f64-max", -f64::MAX, f64::MAX, 2f64.powi(971), -f64::MAX, f64::MAX, 2f64.powi(971), 1.0),
        ];
        for (name, sx, sy, ss, dx, dy, ds, epsilon) in scenarios {
            let source=[PointF64::new(sx,sy),PointF64::new(sx+ss,sy),PointF64::new(sx+ss,sy+ss),PointF64::new(sx,sy+ss)];
            let destination=[PointF64::new(dx,dy),PointF64::new(dx+ds*4.0/3.0,dy),PointF64::new(dx+ds*4.0/3.0,dy+ds*4.0/3.0),PointF64::new(dx,dy+ds)];
            let transform=PerspectiveTransform::from_point_f64(&source,&destination);
            for (edge,delta) in [("before",-epsilon),("at",0.0),("after",epsilon)] {
                let point=PointF64::new(sx+(4.0+delta)*ss,sy+0.25*ss);
                let forward=transform.transform(point);
                let inverse=transform.transform_inverse(forward);
                println!("translated-horizon={name}|{edge}|coeffs={}|point={:016x},{:016x}|forward={:016x},{:016x}|inverse={:016x},{:016x}",
                    transform.print_coeffs(),point.x.to_bits(),point.y.to_bits(),forward.x.to_bits(),forward.y.to_bits(),inverse.x.to_bits(),inverse.y.to_bits());
            }
        }
    }
    fn next(state: &mut u64) -> u64 {
        *state=state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407);
        *state
    }
    fn quad(state: &mut u64) -> [PointF64;4] {
        let x=((next(state)%2001) as i32-1000) as f64/8.0;
        let y=((next(state)%2001) as i32-1000) as f64/8.0;
        let width=32.0+(next(state)%128) as f64;
        let height=32.0+(next(state)%128) as f64;
        let j1=((next(state)%17) as i32-8) as f64/16.0;
        let j2=((next(state)%17) as i32-8) as f64/16.0;
        let j3=((next(state)%17) as i32-8) as f64/16.0;
        let j4=((next(state)%17) as i32-8) as f64/16.0;
        [PointF64::new(x,y),PointF64::new(x+width,y+j1),PointF64::new(x+width+j2,y+height+j3),PointF64::new(x+j4,y+height)]
    }
    fn point_bits(point: PointF64) -> String { format!("{:016x},{:016x}",point.x.to_bits(),point.y.to_bits()) }
    fn points_bits(points: &[PointF64]) -> String { points.iter().map(|point|point_bits(*point)).collect::<Vec<_>>().join(";") }
    #[test] fn seeded_valid_quadrilaterals_pin_full_coefficients_and_forward_inverse_bits() {
        let mut state=0x5052_5350_4354_5631_u64;
        for case in 0..256 {
            let source=quad(&mut state);
            let destination=quad(&mut state);
            let transform=PerspectiveTransform::from_point_f64(&source,&destination);
            let queries=[
                source[0],source[1],source[2],source[3],
                PointF64::new((source[0].x+source[1].x+source[2].x+source[3].x)/4.0,(source[0].y+source[1].y+source[2].y+source[3].y)/4.0),
                PointF64::new(source[0].x*0.125+source[1].x*0.25+source[2].x*0.375+source[3].x*0.25,source[0].y*0.125+source[1].y*0.25+source[2].y*0.375+source[3].y*0.25),
            ];
            let forward=queries.iter().map(|point|transform.transform(*point)).collect::<Vec<_>>();
            let roundtrip=forward.iter().map(|point|transform.transform_inverse(*point)).collect::<Vec<_>>();
            let inverse=destination.iter().map(|point|transform.transform_inverse(*point)).collect::<Vec<_>>();
            let reverse=inverse.iter().map(|point|transform.transform(*point)).collect::<Vec<_>>();
            println!("random-quad={case:03}|src={}|dst={}|coeffs={}|forward={}|roundtrip={}|inverse={}|reverse={}",
                points_bits(&source),points_bits(&destination),transform.print_coeffs(),points_bits(&forward),points_bits(&roundtrip),points_bits(&inverse),points_bits(&reverse));
        }
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

$fixtureDirectory = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Transforms'
New-Item -ItemType Directory -Path $fixtureDirectory -Force | Out-Null
foreach ($profile in @('debug','release')) {
    $profileExecutable = Join-Path $targetRoot "perspective-tests-$profile.exe"
    $rustcArgs = @('--edition=2018','--test',$wrapperFile,'-o',$profileExecutable)
    if ($profile -eq 'release') { $rustcArgs = @('--edition=2018','--test','-O',$wrapperFile,'-o',$profileExecutable) }
    & rustc @rustcArgs
    if ($LASTEXITCODE -ne 0) { throw "Could not compile the pinned $profile perspective tests" }
    $output = @(& $profileExecutable --nocapture --test-threads=1)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex perspective $profile tests failed" }
    $randomLines = @(
        foreach ($line in $output) {
            $index = ([string]$line).IndexOf('random-quad=',[System.StringComparison]::Ordinal)
            if ($index -ge 0) { ([string]$line).Substring($index) }
        }
    )
    if ($randomLines.Count -ne 256) { throw "Expected 256 $profile perspective cases, found $($randomLines.Count)" }
    $actual = [string]::Join("`n",$randomLines) + "`n"
    $fixture = Join-Path $fixtureDirectory "perspective-random-$profile.snap"
    if ($args -contains '-UpdateFixture') {
        [System.IO.File]::WriteAllText($fixture,$actual,[System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n","`n")
        if ($actual -cne $expected) { throw "Pinned $profile seeded perspective output differs from $fixture" }
    }
    $horizonLines = @(
        foreach ($line in $output) {
            $index = ([string]$line).IndexOf('translated-horizon=',[System.StringComparison]::Ordinal)
            if ($index -ge 0) { ([string]$line).Substring($index) }
        }
    )
    if ($horizonLines.Count -ne 120) { throw "Expected 120 $profile translated perspective horizon cases, found $($horizonLines.Count)" }
    $horizonActual = [string]::Join("`n",$horizonLines) + "`n"
    $horizonFixture = Join-Path $fixtureDirectory "perspective-translated-horizons-$profile.snap"
    if ($args -contains '-UpdateFixture') {
        [System.IO.File]::WriteAllText($horizonFixture,$horizonActual,[System.Text.UTF8Encoding]::new($false))
    } else {
        $horizonExpected = [System.IO.File]::ReadAllText($horizonFixture).Replace("`r`n","`n")
        if ($horizonActual -cne $horizonExpected) { throw "Pinned $profile translated perspective horizon output differs from $horizonFixture" }
    }
    $overflowLines = @(
        foreach ($line in $output) {
            $index = ([string]$line).IndexOf('overflow-cancel-',[System.StringComparison]::Ordinal)
            if ($index -ge 0) { ([string]$line).Substring($index) }
        }
    )
    if ($overflowLines.Count -ne 4) { throw "Expected four $profile projective overflow-cancellation sign cases, found $($overflowLines.Count)" }
    $overflowActual = [string]::Join("`n",$overflowLines) + "`n"
    $overflowFixture = Join-Path $fixtureDirectory "perspective-overflow-cancel-$profile.snap"
    if ($args -contains '-UpdateFixture') {
        [System.IO.File]::WriteAllText($overflowFixture,$overflowActual,[System.Text.UTF8Encoding]::new($false))
    } else {
        $overflowExpected = [System.IO.File]::ReadAllText($overflowFixture).Replace("`r`n","`n")
        if ($overflowActual -cne $overflowExpected) { throw "Pinned $profile projective overflow cancellation differs from $overflowFixture" }
    }
    $coefficientOverflowLines = @(
        foreach ($line in $output) {
            $index = ([string]$line).IndexOf('overflow-coeff-cancel-',[System.StringComparison]::Ordinal)
            if ($index -ge 0) { ([string]$line).Substring($index) }
        }
    )
    if ($coefficientOverflowLines.Count -ne 24) { throw "Expected 24 $profile projective coefficient overflow cases, found $($coefficientOverflowLines.Count)" }
    $coefficientOverflowActual = [string]::Join("`n",$coefficientOverflowLines) + "`n"
    $coefficientOverflowFixture = Join-Path $fixtureDirectory "perspective-overflow-coefficients-$profile.snap"
    if ($args -contains '-UpdateFixture') {
        [System.IO.File]::WriteAllText($coefficientOverflowFixture,$coefficientOverflowActual,[System.Text.UTF8Encoding]::new($false))
    } else {
        $coefficientOverflowExpected = [System.IO.File]::ReadAllText($coefficientOverflowFixture).Replace("`r`n","`n")
        if ($coefficientOverflowActual -cne $coefficientOverflowExpected) { throw "Pinned $profile projective coefficient overflow cases differ from $coefficientOverflowFixture" }
    }
}
if ($args -contains '-UpdateFixture') { Write-Host 'Updated 256 seeded, 120 translated-horizon, and 24 overflow-coefficient perspective cases from exact-baseline Rust Debug and Release.' }
else { Write-Host 'Pinned Debug/Release perspective outputs match the seeded, translated-horizon, and overflow-coefficient fixtures.' }
