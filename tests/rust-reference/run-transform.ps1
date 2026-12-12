$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\transform'
$sourceFile = Join-Path $targetRoot 'transform.rs'
$wrapperFile = Join-Path $targetRoot 'transform_reference.rs'
$testExecutable = Join-Path $targetRoot 'transform-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) { throw "VisionCortex full clone not found at $sourceRepo" }
New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/transform.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read transform.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8
$sourceInclude = $sourceFile.Replace('\', '/')

@"
#![allow(dead_code)]
#[derive(Copy,Clone,PartialEq,Default,Debug)]
pub struct PointI32 { pub x:i32, pub y:i32 }
#[derive(Copy,Clone,PartialEq,Default,Eq,Debug)]
pub struct BoundingRect { pub left:i32,pub top:i32,pub right:i32,pub bottom:i32 }
impl BoundingRect {
    pub fn new_x_y_w_h(x:i32,y:i32,w:i32,h:i32)->Self { Self{left:x,top:y,right:x+w,bottom:y+h} }
    pub fn width(self)->i32 { self.right-self.left }
    pub fn height(self)->i32 { self.bottom-self.top }
    pub fn is_empty(self)->bool { self.width()==0 && self.height()==0 }
}
mod transform { include!(r#"$sourceInclude"#); }
use transform::{RectangularTransform,Transform};
#[cfg(test)] mod tests {
    use super::*;
    #[test] fn negative_fractional_division_truncates_toward_zero() {
        let t=RectangularTransform::new_rect_rect(BoundingRect::new_x_y_w_h(0,0,3,3),BoundingRect::new_x_y_w_h(10,20,1,1));
        assert_eq!(t.transform(&PointI32{x:-1,y:-1}),PointI32{x:10,y:20});
        assert_eq!(t.transform(&PointI32{x:2,y:2}),PointI32{x:10,y:20});
    }
    #[test] fn one_empty_rect_causes_passthrough() {
        let t=RectangularTransform::new_rect_rect(BoundingRect::default(),BoundingRect::new_x_y_w_h(10,20,5,5));
        let p=PointI32{x:-7,y:12}; assert_eq!(t.transform(&p),p);
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned transform tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex transform tests failed' }
