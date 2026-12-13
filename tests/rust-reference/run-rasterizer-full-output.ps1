$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$scratch = Join-Path $repoRoot 'target\rust-reference\rasterizer-full-output'
New-Item -ItemType Directory -Path $scratch -Force | Out-Null
$sourcePath = Join-Path $scratch 'rasterizer.rs'
$source = & git -C $sourceRepo show "${baseline}:src/shape/rasterizer.rs"
if ($LASTEXITCODE -ne 0) { throw 'Could not read pinned VisionCortex rasterizer.rs' }
[System.IO.File]::WriteAllText($sourcePath, [string]::Join("`n", $source) + "`n", [System.Text.UTF8Encoding]::new($false))
$sourceInclude = $sourcePath.Replace('\', '/')
$wrapper = @"
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub struct PointI32 { pub x:i32, pub y:i32 }
impl PointI32 { pub fn new(x:i32,y:i32)->Self { Self{x,y} } }
pub struct BinaryImage { width:usize, height:usize, pixels:Vec<bool> }
impl BinaryImage {
    pub fn new_w_h(width:usize,height:usize)->Self { Self{width,height,pixels:vec![false;width*height]} }
    pub fn set_pixel_safe(&mut self,x:i32,y:i32,value:bool) {
        if x>=0 && y>=0 && (x as usize)<self.width && (y as usize)<self.height { self.pixels[y as usize*self.width+x as usize]=value; }
    }
}
#[path="$sourceInclude"] mod rasterizer;
use std::panic::{catch_unwind,AssertUnwindSafe};
fn line(name:&str,a:(i32,i32),b:(i32,i32)) {
    let result=catch_unwind(AssertUnwindSafe(|| rasterizer::bresenham(PointI32::new(a.0,a.1),PointI32::new(b.0,b.1)).map(|p|format!("{},{}",p.x,p.y)).collect::<Vec<_>>().join(";")));
    match result { Ok(points)=>println!("line:{name}=ok:{points}"),Err(_)=>println!("line:{name}=panic") }
}
fn triangle(name:&str,a:(i32,i32),b:(i32,i32),c:(i32,i32)) {
    let result=catch_unwind(AssertUnwindSafe(|| rasterizer::walk_triangle(&[PointI32::new(a.0,a.1),PointI32::new(b.0,b.1),PointI32::new(c.0,c.1)]).map(|p|format!("{},{}",p.x,p.y)).collect::<Vec<_>>().join(";")));
    match result { Ok(points)=>println!("triangle:{name}=ok:{points}"),Err(_)=>println!("triangle:{name}=panic") }
}
fn main() {
    std::panic::set_hook(Box::new(|_|{}));
    line("horizontal",(0,0),(4,0));
    line("vertical",(2,-2),(2,2));
    line("diagonal",(0,0),(4,4));
    line("shallow-reverse",(4,1),(0,0));
    line("steep-reverse",(1,4),(0,0));
    line("point",(3,-2),(3,-2));
    triangle("right",(0,0),(4,4),(4,0));
    triangle("scalene",(1,1),(8,4),(4,8));
    triangle("flat",(0,2),(2,2),(4,2));
    triangle("repeated",(1,1),(1,1),(3,3));
}
"@
$wrapperPath = Join-Path $scratch 'main.rs'
[System.IO.File]::WriteAllText($wrapperPath, $wrapper, [System.Text.UTF8Encoding]::new($false))
$updateFixture = $args -contains '-UpdateFixture'
foreach ($configuration in @('debug', 'release')) {
    $binary = Join-Path $scratch "rasterizer-full-$configuration.exe"
    $flags = if ($configuration -eq 'debug') { @('-C','debug-assertions=yes','-C','overflow-checks=yes') } else { @('-C','opt-level=3','-C','debug-assertions=no','-C','overflow-checks=no') }
    & rustc $wrapperPath @flags '-o' $binary
    if ($LASTEXITCODE -ne 0) { throw "Could not compile pinned rasterizer $configuration oracle" }
    $lines = @(& $binary)
    if ($LASTEXITCODE -ne 0) { throw "Pinned rasterizer $configuration oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    $fixture = Join-Path $repoRoot "tests\VisionCortex.Tests\Fixtures\Rasterizer\full-output-$configuration.snap"
    if ($updateFixture) {
        New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Pinned rasterizer output differs from $fixture" }
    }
}
Write-Host 'Complete rasterizer line and triangle outputs match pinned Rust Debug and Release profiles.'
