$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\path-simplify'
$sourceFile = Join-Path $targetRoot 'simplify.rs'
$wrapperFile = Join-Path $targetRoot 'path_simplify_reference.rs'
$testExecutable = Join-Path $targetRoot 'path-simplify-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) { throw "VisionCortex full clone not found at $sourceRepo" }
New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/path/simplify.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read simplify.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8
$sourceInclude = $sourceFile.Replace('\', '/')

@"
#![allow(dead_code)]
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct PointI32 { pub x: i32, pub y: i32 }
impl PointI32 { pub fn new(x:i32,y:i32)->Self { Self{x,y} } }
#[derive(Clone, Debug, Default, PartialEq, Eq)]
pub struct PathI32 { pub path: Vec<PointI32> }
impl PathI32 { pub fn new()->Self { Self::default() } pub fn add(&mut self,p:PointI32){self.path.push(p)} }
mod path {
    pub mod util {
        use crate::PointI32;
        pub fn signed_area(a:PointI32,b:PointI32,c:PointI32)->i32 { (b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x) }
    }
    pub mod simplify { include!(r#"$sourceInclude"#); }
}
#[cfg(test)] mod tests {
    use crate::{PathI32,PointI32};
    use crate::path::simplify::{Dir,PathSimplify};
    fn path(points:&[(i32,i32)])->PathI32 { PathI32{path:points.iter().map(|&(x,y)|PointI32::new(x,y)).collect()} }
    #[test] fn staircase_matches_pinned_source() {
        let p=path(&[(0,0),(1,0),(1,1),(2,1),(2,2),(0,2),(0,0)]);
        assert_eq!(PathSimplify::remove_staircase(&p,true).path,path(&[(0,0),(1,0),(2,1),(2,2),(0,2),(0,0)]).path);
        assert_eq!(PathSimplify::remove_staircase(&p,false).path,path(&[(0,0),(1,1),(0,2),(0,0)]).path);
    }
    #[test] fn penalty_matches_pinned_source() {
        let p=path(&[(0,0),(1,0),(2,2),(3,0)]);
        assert_eq!(PathSimplify::limit_penalties(&p).path,path(&[(0,0),(2,2),(3,0)]).path);
    }
    #[test] fn public_direction_enum_order_is_stable() {
        assert_eq!(Dir::Up as u8,0); assert_eq!(Dir::Right as u8,1);
        assert_eq!(Dir::Down as u8,2); assert_eq!(Dir::Left as u8,3);
    }
    #[test] fn extreme_i32_simplifier_outcomes_match_profile() {
        use std::panic::{catch_unwind, AssertUnwindSafe};
        let p=path(&[(i32::MIN,0),(0,0),(i32::MAX,1)]);
        let staircase=catch_unwind(AssertUnwindSafe(|| PathSimplify::remove_staircase(&p,true)));
        let penalties=catch_unwind(AssertUnwindSafe(|| PathSimplify::limit_penalties(&p)));
        let describe=|result:Result<PathI32,Box<dyn std::any::Any+Send>>| match result {
            Ok(path)=>format!("ok:{}",path.path.iter().map(|p|format!("{},{}",p.x,p.y)).collect::<Vec<_>>().join(";")),
            Err(_)=>"panic".to_owned(),
        };
        let staircase=describe(staircase); let penalties=describe(penalties);
        println!("staircase-extreme={staircase}"); println!("penalties-extreme={penalties}");
        #[cfg(debug_assertions)] { assert_eq!(staircase,"panic"); assert_eq!(penalties,"panic"); }
        #[cfg(not(debug_assertions))] {
            assert_eq!(staircase,"ok:-2147483648,0;0,0;2147483647,1");
            assert_eq!(penalties,"ok:-2147483648,0;2147483647,1");
        }
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

foreach ($configuration in @('debug', 'release')) {
    $executable = Join-Path $targetRoot "path-simplify-tests-$configuration.exe"
    $flags = if ($configuration -eq 'debug') { @('-C','debug-assertions=yes','-C','overflow-checks=yes') } else { @('-C','opt-level=3','-C','debug-assertions=no','-C','overflow-checks=no') }
    & rustc --edition=2018 --test $wrapperFile @flags -o $executable
    if ($LASTEXITCODE -ne 0) { throw "Could not compile the pinned path simplification $configuration tests" }
    & $executable --nocapture
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex path simplification $configuration tests failed" }
}
