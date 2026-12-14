$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\path-walker'
$sourceFile = Join-Path $targetRoot 'walker.rs'
$simplifyFile = Join-Path $targetRoot 'simplify.rs'
$wrapperFile = Join-Path $targetRoot 'path_walker_reference.rs'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) { throw "VisionCortex full clone not found at $sourceRepo" }
New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/path/walker.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read path/walker.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8
$simplify = git -C $sourceRepo show "${baseline}:src/path/simplify.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read path/simplify.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $simplifyFile -Value $simplify -Encoding utf8
$sourceInclude = $sourceFile.Replace('\', '/')
$simplifyInclude = $simplifyFile.Replace('\', '/')

@"
#![allow(dead_code)]
use std::ops::Add;
#[derive(Clone,Copy,Debug,Default,PartialEq,Eq)]
pub struct PointI32 { pub x:i32,pub y:i32 }
impl Add for PointI32 { type Output=Self; fn add(self,b:Self)->Self { Self{x:self.x+b.x,y:self.y+b.y} } }
#[derive(Clone,Debug,Default,PartialEq,Eq)]
pub struct PathI32 { pub path:Vec<PointI32> }
impl PathI32 { pub fn new()->Self{Self::default()} pub fn add(&mut self,p:PointI32){self.path.push(p)} }
#[derive(Clone,Default)]
pub struct BinaryImage { pixels:Vec<bool>,pub width:usize,pub height:usize }
impl BinaryImage {
    pub fn new_w_h(width:usize,height:usize)->Self { Self{pixels:vec![false;width*height],width,height} }
    pub fn set_pixel(&mut self,x:usize,y:usize,value:bool) { self.pixels[y*self.width+x]=value; }
    pub fn get_pixel_at_safe(&self,p:PointI32)->bool {
        p.x>=0&&p.y>=0&&(p.x as usize)<self.width&&(p.y as usize)<self.height&&self.pixels[p.y as usize*self.width+p.x as usize]
    }
    pub fn from_string(text:&str)->Self {
        let rows:Vec<_>=text.lines().collect();let width=rows.first().map_or(0,|r|r.len());let mut image=Self::new_w_h(width,rows.len());
        for (y,row) in rows.iter().enumerate(){for (x,ch) in row.chars().enumerate(){image.set_pixel(x,y,ch=='*');}} image
    }
}
#[path="$sourceInclude"] mod walker;
mod path {
    pub mod util { use crate::PointI32; pub fn signed_area(a:PointI32,b:PointI32,c:PointI32)->i32{(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x)} }
    pub mod simplify { include!(r#"$simplifyInclude"#); }
}
#[cfg(test)] mod tests {
    use crate::{BinaryImage,PathI32,PointI32}; use crate::walker::PathWalker; use crate::path::simplify::PathSimplify;
    fn walk(mask:&str,start:(i32,i32),clockwise:bool)->Vec<PointI32>{
        PathWalker::new(&BinaryImage::from_string(mask),PointI32{x:start.0,y:start.1},clockwise).collect()
    }
    fn points(values:&[(i32,i32)])->Vec<PointI32>{values.iter().map(|&(x,y)|PointI32{x,y}).collect()}
    fn polygon(mask:&str,start:(i32,i32),clockwise:bool)->Vec<PointI32>{
        let raw=PathI32{path:walk(mask,start,clockwise)};
        PathSimplify::limit_penalties(&PathSimplify::remove_staircase(&raw,clockwise)).path
    }
    #[test] fn full_rectangle_winding_sequences(){
        let mask="***\n***\n";
        assert_eq!(walk(mask,(0,0),true),points(&[(0,0),(3,0),(3,2),(0,2),(0,0)]));
        assert_eq!(walk(mask,(0,0),false),points(&[(0,0),(0,2),(3,2),(3,0),(0,0)]));
    }
    #[test] fn concave_component_sequence(){
        let mask="***\n*--\n***\n";
        assert_eq!(walk(mask,(0,0),true),points(&[(0,0),(3,0),(3,1),(1,1),(1,2),(3,2),(3,3),(0,3),(0,0)]));
        assert_eq!(walk(mask,(0,0),false),points(&[(0,0),(0,3),(3,3),(3,2),(1,2),(1,1),(3,1),(3,0),(0,0)]));
    }
    #[test] fn ring_outer_and_inner_sequences(){
        let mask="*****\n*---*\n*---*\n*---*\n*****\n";
        assert_eq!(walk(mask,(0,0),true),points(&[(0,0),(5,0),(5,5),(0,5),(0,0)]));
        assert_eq!(walk(mask,(1,1),true),points(&[(1,1),(4,1),(4,4),(1,4),(1,1)]));
    }
    #[test] fn degenerate_singleton_and_one_pixel_wide_components(){
        assert_eq!(walk("*\n",(0,0),true),points(&[(0,0),(1,0),(1,1),(0,1),(0,0)]));
        assert_eq!(walk("***\n",(0,0),true),points(&[(0,0),(3,0),(3,1),(0,1),(0,0)]));
        assert_eq!(walk("*\n*\n*\n",(0,0),false),points(&[(0,0),(0,3),(1,3),(1,0),(0,0)]));
    }
    #[test] fn missing_boundary_panics_instead_of_returning_a_partial_walk(){
        let image=BinaryImage::from_string("**\n**\n");
        assert!(std::panic::catch_unwind(std::panic::AssertUnwindSafe(|| PathWalker::new(&image,PointI32{x:8,y:8},true).collect::<Vec<_>>())).is_err());
    }
    #[test] fn polygon_mode_full_output_examples(){
        assert_eq!(polygon("**\n*-\n",(0,0),true),points(&[(0,0),(2,1),(0,2),(0,0)]));
        assert_eq!(polygon("**\n*-\n",(0,0),false),points(&[(0,0),(1,2),(2,0),(0,0)]));
        assert_eq!(polygon("***\n*--\n***\n",(0,0),true),points(&[(0,0),(3,1),(3,3),(0,3),(0,0)]));
    }
}
"@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

foreach ($profile in @('debug','release')) {
    $testExecutable = Join-Path $targetRoot "path-walker-tests-$profile.exe"
    $rustcArgs = @('--edition=2018','--test',$wrapperFile)
    if ($profile -eq 'release') { $rustcArgs += @('-C','opt-level=3') }
    $rustcArgs += @('-o',$testExecutable)
    & rustc @rustcArgs
    if ($LASTEXITCODE -ne 0) { throw "Could not compile the pinned path-walker $profile tests" }
    & $testExecutable --nocapture
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex path-walker $profile tests failed" }
}
