$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\sat'
$sourceFile = Join-Path $targetRoot 'sat.rs'
$wrapperFile = Join-Path $targetRoot 'sat_reference.rs'
$testExecutable = Join-Path $targetRoot 'sat-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/image/sat.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read image/sat.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
#![allow(dead_code)]

#[derive(Clone, Copy)]
pub struct PointI32 { pub x: i32, pub y: i32 }
impl PointI32 { pub fn new(x: i32, y: i32) -> Self { Self { x, y } } }

#[derive(Clone, Copy)]
pub struct Color { pub r: u8, pub g: u8, pub b: u8 }
impl Color { pub fn new(r: u8, g: u8, b: u8) -> Self { Self { r, g, b } } }

pub struct ColorImage { pub pixels: Vec<Color>, pub width: usize, pub height: usize }
impl ColorImage {
    pub fn new_w_h(width: usize, height: usize) -> Self {
        Self { pixels: vec![Color::new(0, 0, 0); width * height], width, height }
    }
    pub fn get_pixel(&self, x: usize, y: usize) -> Color { self.pixels[y * self.width + x] }
    pub fn set_pixel_at(&mut self, index: usize, color: &Color) { self.pixels[index] = *color; }
}

#[path = "sat.rs"]
mod sat;
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned SAT tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex SAT tests failed' }
