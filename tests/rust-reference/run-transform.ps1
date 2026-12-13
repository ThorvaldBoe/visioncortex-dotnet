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
    #[test] fn rectangular_transform_extreme_arithmetic_matches_profile() {
        use std::panic::{catch_unwind,AssertUnwindSafe};
        let cases=[
            (RectangularTransform::new_rect_rect(BoundingRect{left:0,top:0,right:2,bottom:1},BoundingRect{left:0,top:0,right:2,bottom:1}),PointI32{x:i32::MAX,y:0}),
            (RectangularTransform::new_rect_rect(BoundingRect{left:0,top:0,right:1,bottom:1},BoundingRect{left:i32::MAX-1,top:0,right:i32::MAX,bottom:1}),PointI32{x:2,y:0}),
            (RectangularTransform::new_rect_rect(BoundingRect{left:0,top:0,right:-1,bottom:1},BoundingRect{left:0,top:0,right:1,bottom:1}),PointI32{x:i32::MIN,y:0}),
        ];
        let outcomes=cases.iter().map(|(transform,point)| match catch_unwind(AssertUnwindSafe(|| transform.transform(point))) {
            Ok(p)=>format!("ok:{},{}",p.x,p.y),Err(_)=>"panic".to_owned(),
        }).collect::<Vec<_>>();
        println!("extreme={}",outcomes.join("|"));
        #[cfg(debug_assertions)] assert_eq!(outcomes,["panic","panic","panic"]);
        #[cfg(not(debug_assertions))] assert_eq!(outcomes,["ok:-1,0","ok:-2147483648,0","panic"]);
    }
    fn next(state:&mut u64)->u64 { *state=state.wrapping_mul(6364136223846793005).wrapping_add(1442695040888963407); *state }
    fn coord(state:&mut u64)->i32 { next(state) as i32 }
    fn capture_point(transform:&RectangularTransform,point:PointI32)->String {
        use std::panic::{catch_unwind,AssertUnwindSafe};
        match catch_unwind(AssertUnwindSafe(||transform.transform(&point))) { Ok(p)=>format!("ok:{},{}",p.x,p.y),Err(_)=>"panic".into() }
    }
    fn capture_rect(transform:&RectangularTransform,rect:BoundingRect)->String {
        use std::panic::{catch_unwind,AssertUnwindSafe};
        match catch_unwind(AssertUnwindSafe(||transform.transform_rect(&rect))) { Ok(r)=>format!("ok:{},{},{},{}",r.left,r.top,r.right,r.bottom),Err(_)=>"panic".into() }
    }
    #[test] fn seeded_rectangular_transform_outputs_and_profile_failures() {
        std::panic::set_hook(Box::new(|_|{}));
        let mut state=0x5452_414e_5346_5631_u64;
        for case in 0..256 {
            let a_left=(next(&mut state)%2_000_001) as i32-1_000_000;
            let a_top=(next(&mut state)%2_000_001) as i32-1_000_000;
            let a_width=1+(next(&mut state)%65535) as i32;
            let a_height=1+(next(&mut state)%65535) as i32;
            let b_width=1+(next(&mut state)%65535) as i32;
            let b_height=1+(next(&mut state)%65535) as i32;
            let b_left=(coord(&mut state)).clamp(i32::MIN,i32::MAX-b_width);
            let b_top=(coord(&mut state)).clamp(i32::MIN,i32::MAX-b_height);
            let a=BoundingRect{left:a_left,top:a_top,right:a_left+a_width,bottom:a_top+a_height};
            let b=BoundingRect{left:b_left,top:b_top,right:b_left+b_width,bottom:b_top+b_height};
            let transform=RectangularTransform::new_rect_rect(a,b);
            let point=PointI32{x:coord(&mut state),y:coord(&mut state)};
            let rect=BoundingRect{left:coord(&mut state),top:coord(&mut state),right:coord(&mut state),bottom:coord(&mut state)};
            println!("random-transform={case:03}|a={},{},{},{}|b={},{},{},{}|p={},{}|point={}|r={},{},{},{}|rect={}",
                a.left,a.top,a.right,a.bottom,b.left,b.top,b.right,b.bottom,point.x,point.y,capture_point(&transform,point),rect.left,rect.top,rect.right,rect.bottom,capture_rect(&transform,rect));
        }
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

foreach ($configuration in @('debug', 'release')) {
    $executable = Join-Path $targetRoot "transform-tests-$configuration.exe"
    $flags = if ($configuration -eq 'debug') { @('-C','debug-assertions=yes','-C','overflow-checks=yes') } else { @('-C','opt-level=3','-C','debug-assertions=no','-C','overflow-checks=no') }
    & rustc --edition=2018 --test $wrapperFile @flags -o $executable
    if ($LASTEXITCODE -ne 0) { throw "Could not compile pinned transform $configuration tests" }
    $output = @(& $executable --nocapture --test-threads=1)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex transform $configuration tests failed" }
    $randomLines = @(
        foreach ($line in $output) {
            $index = ([string]$line).IndexOf('random-transform=',[System.StringComparison]::Ordinal)
            if ($index -ge 0) { ([string]$line).Substring($index) }
        }
    )
    if ($randomLines.Count -ne 256) { throw "Expected 256 $configuration transform cases, found $($randomLines.Count)" }
    $actual = [string]::Join("`n",$randomLines) + "`n"
    $fixtureDirectory = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Transforms'
    New-Item -ItemType Directory -Path $fixtureDirectory -Force | Out-Null
    $fixture = Join-Path $fixtureDirectory "rectangular-random-$configuration.snap"
    if ($args -contains '-UpdateFixture') {
        [System.IO.File]::WriteAllText($fixture,$actual,[System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n","`n")
        if ($actual -cne $expected) { throw "Pinned $configuration rectangular-transform outputs differ from $fixture" }
    }
}
if ($args -contains '-UpdateFixture') { Write-Host 'Updated all 256 pinned rectangular-transform cases in Debug and Release.' }
else { Write-Host 'All 256 pinned rectangular-transform cases match in Debug and Release.' }
