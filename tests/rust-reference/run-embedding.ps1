$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\embedding'
$embeddingFile = Join-Path $targetRoot 'embedding.rs'
$walkerFile = Join-Path $targetRoot 'walker.rs'
$wrapperFile = Join-Path $targetRoot 'embedding_reference.rs'
$testExecutable = Join-Path $targetRoot 'embedding-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
foreach ($entry in @(@('image/embedding.rs', $embeddingFile), @('path/walker.rs', $walkerFile))) {
    $contents = git -C $sourceRepo show "${baseline}:src/$($entry[0])"
    if ($LASTEXITCODE -ne 0) { throw "Could not read $($entry[0]) from VisionCortex $baseline" }
    Set-Content -LiteralPath $entry[1] -Value $contents -Encoding utf8
}

@'
#![allow(dead_code)]

use std::fmt;
use std::ops::Add;

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct PointI32 { pub x: i32, pub y: i32 }
impl PointI32 { pub fn new(x: i32, y: i32) -> Self { Self { x, y } } }
impl Add for PointI32 {
    type Output = Self;
    fn add(self, other: Self) -> Self { Self::new(self.x + other.x, self.y + other.y) }
}

#[derive(Clone, Default)]
pub struct BinaryImage { pixels: Vec<bool>, pub width: usize, pub height: usize }
impl BinaryImage {
    pub fn new_w_h(width: usize, height: usize) -> Self { Self { pixels: vec![false; width * height], width, height } }
    pub fn set_pixel(&mut self, x: usize, y: usize, value: bool) { self.pixels[y * self.width + x] = value; }
    pub fn get_pixel_at_safe(&self, point: PointI32) -> bool {
        point.x >= 0 && point.y >= 0 && point.x < self.width as i32 && point.y < self.height as i32
            && self.pixels[point.y as usize * self.width + point.x as usize]
    }
    pub fn from_string(text: &str) -> Self {
        let rows: Vec<_> = text.lines().collect();
        let width = rows.first().map_or(0, |row| row.len());
        let mut image = Self::new_w_h(width, rows.len());
        for (y, row) in rows.iter().enumerate() { for (x, ch) in row.chars().enumerate() { image.set_pixel(x, y, ch == '*'); }}
        image
    }
}
impl fmt::Display for BinaryImage {
    fn fmt(&self, output: &mut fmt::Formatter<'_>) -> fmt::Result {
        for y in 0..self.height { for x in 0..self.width { write!(output, "{}", if self.pixels[y * self.width + x] { '*' } else { '-' })?; } writeln!(output)?; }
        Ok(())
    }
}

#[derive(Clone, Copy, Default)]
pub struct Color { pub r: u8, pub g: u8, pub b: u8, pub a: u8 }
impl Color {
    pub fn new(r: u8, g: u8, b: u8) -> Self { Self { r, g, b, a: 255 } }
    pub fn ave_4(w: Self, x: Self, y: Self, z: Self) -> Self {
        Self { r: ((w.r as u32 + x.r as u32 + y.r as u32 + z.r as u32) / 4) as u8,
            g: ((w.g as u32 + x.g as u32 + y.g as u32 + z.g as u32) / 4) as u8,
            b: ((w.b as u32 + x.b as u32 + y.b as u32 + z.b as u32) / 4) as u8,
            a: ((w.a as u32 + x.a as u32 + y.a as u32 + z.a as u32) / 4) as u8 }
    }
    pub fn rgb_u8(&self) -> [u8; 3] { [self.r, self.g, self.b] }
}

#[derive(Default)]
pub struct ColorImage { pixels: Vec<Color>, pub width: usize, pub height: usize }
impl ColorImage {
    pub fn new_w_h(width: usize, height: usize) -> Self { Self { pixels: vec![Color::default(); width * height], width, height } }
    pub fn set_pixel(&mut self, x: usize, y: usize, color: &Color) { self.pixels[y * self.width + x] = *color; }
    pub fn get_pixel(&self, x: usize, y: usize) -> Color { self.pixels[y * self.width + x] }
    pub fn get_pixel_at(&self, index: usize) -> Color { self.pixels[index] }
    pub fn to_binary_image(&self, predicate: impl Fn(Color) -> bool) -> BinaryImage {
        let mut image = BinaryImage::new_w_h(self.width, self.height);
        for y in 0..self.height { for x in 0..self.width { image.set_pixel(x, y, predicate(self.get_pixel(x, y))); }}
        image
    }
}

#[path = "walker.rs"]
mod walker;
pub use walker::SpiralWalker;
#[path = "embedding.rs"]
mod embedding;

#[test]
fn ideal_image_size_accepts_native_usize_bounds() {
    assert_eq!(embedding::ImageEmbedding::ideal_image_size(usize::MAX, usize::MAX), (128, 128));
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned embedding and spiral-walker tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex embedding and spiral-walker tests failed' }
