$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\sampler'
$boundsFile = Join-Path $targetRoot 'bound.rs'
$setsFile = Join-Path $targetRoot 'disjoint_sets.rs'
$samplerFile = Join-Path $targetRoot 'sampler.rs'
$wrapperFile = Join-Path $targetRoot 'sampler_reference.rs'
$testExecutable = Join-Path $targetRoot 'sampler-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
foreach ($entry in @(@('bound.rs', $boundsFile), @('disjoint_sets.rs', $setsFile), @('sampler.rs', $samplerFile))) {
    $contents = git -C $sourceRepo show "${baseline}:src/$($entry[0])"
    if ($LASTEXITCODE -ne 0) { throw "Could not read $($entry[0]) from VisionCortex $baseline" }
    Set-Content -LiteralPath $entry[1] -Value $contents -Encoding utf8
}

@'
#![allow(dead_code)]

use std::fmt;
use std::ops::{Add, Neg, Sub};

#[derive(Clone, Copy, Debug, Default, PartialEq, Eq)]
pub struct PointI32 { pub x: i32, pub y: i32 }
impl PointI32 {
    pub fn new(x: i32, y: i32) -> Self { Self { x, y } }
    pub fn translate(self, offset: Self) -> Self { self + offset }
    pub fn dot(self, other: Self) -> i32 { self.x * other.x + self.y * other.y }
    pub fn rotate_90deg(self, origin: Self, clockwise: bool) -> Self {
        if clockwise {
            Self::new(-(self.y - origin.y) + origin.x, (self.x - origin.x) + origin.y)
        } else {
            Self::new((self.y - origin.y) + origin.x, -(self.x - origin.x) + origin.y)
        }
    }
}
impl Add for PointI32 {
    type Output = Self;
    fn add(self, other: Self) -> Self { Self::new(self.x + other.x, self.y + other.y) }
}
impl Sub for PointI32 {
    type Output = Self;
    fn sub(self, other: Self) -> Self { Self::new(self.x - other.x, self.y - other.y) }
}
impl Neg for PointI32 {
    type Output = Self;
    fn neg(self) -> Self { Self::new(-self.x, -self.y) }
}

#[derive(Clone, Copy, Debug, Default, PartialEq)]
pub struct PointF64 { pub x: f64, pub y: f64 }
impl PointF64 { pub fn new(x: f64, y: f64) -> Self { Self { x, y } } }
impl Add for PointF64 {
    type Output = Self;
    fn add(self, other: Self) -> Self { Self::new(self.x + other.x, self.y + other.y) }
}

#[path = "disjoint_sets.rs"]
mod disjoint_sets;
#[path = "bound.rs"]
mod bound;
pub use bound::BoundingRect;

#[derive(Clone)]
pub struct BinaryImage { pub pixels: Vec<bool>, pub width: usize, pub height: usize }
impl BinaryImage {
    pub fn new_w_h(width: usize, height: usize) -> Self { Self { pixels: vec![false; width * height], width, height } }
    pub fn get_pixel(&self, x: usize, y: usize) -> bool { self.pixels[y * self.width + x] }
    pub fn get_pixel_safe(&self, x: i32, y: i32) -> bool {
        x >= 0 && y >= 0 && x < self.width as i32 && y < self.height as i32 && self.get_pixel(x as usize, y as usize)
    }
    pub fn set_pixel(&mut self, x: usize, y: usize, value: bool) { self.pixels[y * self.width + x] = value; }
    pub fn crop_with_rect(&self, rect: BoundingRect) -> Self {
        let mut result = Self::new_w_h(rect.width() as usize, rect.height() as usize);
        for y in rect.top..rect.bottom { for x in rect.left..rect.right {
            if self.get_pixel(x as usize, y as usize) { result.set_pixel((x - rect.left) as usize, (y - rect.top) as usize, true); }
        }}
        result
    }
    pub fn bounding_rect(&self) -> BoundingRect {
        let mut rect = BoundingRect::default();
        for y in 0..self.height { for x in 0..self.width { if self.get_pixel(x, y) { rect.add_x_y(x as i32, y as i32); } }}
        rect
    }
    pub fn from_string(text: &str) -> Self {
        let lines: Vec<_> = text.lines().collect();
        let width = lines.first().map_or(0, |line| line.len());
        let mut result = Self::new_w_h(width, lines.len());
        for (y, line) in lines.iter().enumerate() { for (x, ch) in line.chars().enumerate() { result.set_pixel(x, y, ch == '*'); }}
        result
    }
}
impl fmt::Display for BinaryImage {
    fn fmt(&self, output: &mut fmt::Formatter<'_>) -> fmt::Result {
        for y in 0..self.height { for x in 0..self.width { write!(output, "{}", if self.get_pixel(x, y) { '*' } else { '-' })?; } writeln!(output)?; }
        Ok(())
    }
}

#[derive(Clone, Copy)]
pub struct Color { pub r: u8 }
pub struct ColorImage { pixels: Vec<Color>, pub width: usize, pub height: usize }
impl ColorImage {
    pub fn new_w_h(width: usize, height: usize) -> Self { Self { pixels: vec![Color { r: 255 }; width * height], width, height } }
    pub fn get_pixel(&self, x: usize, y: usize) -> Color { self.pixels[y * self.width + x] }
    pub fn get_pixel_at(&self, index: usize) -> Color { self.pixels[index] }
}

#[path = "sampler.rs"]
mod sampler;

#[test]
fn empty_dimensions_and_out_of_range_region_failures_match_edge_contract() {
    let empty = BinaryImage::new_w_h(0, 2);
    let zero = sampler::BinaryImageSampler::new_with_size(&empty, 0);
    assert_eq!(zero.image.width, 0);
    assert_eq!(zero.image.height, 0);
    assert_eq!(zero.image.to_string(), "");

    let expanded = sampler::BinaryImageSampler::new_with_size(&empty, 2);
    assert_eq!(expanded.image.to_string(), "--\n--\n");

    let color = ColorImage::new_w_h(0, 2);
    let gray = sampler::GrayscaleSampler::new_with_size(&color, 2);
    assert_eq!(gray.sample(0, 0, 2, 2), 0);

    let binary = sampler::BinaryImageSampler::new_with_size(&BinaryImage::from_string("*"), 1);
    assert!(std::panic::catch_unwind(|| binary.sample(0, 0, 2, 2)).is_err());
    let binary = sampler::BinaryImageSampler::new_with_size(&BinaryImage::from_string("*-\n**"), 2);
    let mut flat_index = BinaryImage::new_w_h(2, 2);
    flat_index.set_pixel(2, 0, true);
    assert!(flat_index.get_pixel(0, 1));
    assert!(flat_index.get_pixel(2, 0));
    assert!(!flat_index.get_pixel_safe(2, 0));
    let source = BinaryImage::from_string("*");
    let mut destination = BinaryImage::new_w_h(2, 2);
    sampler::BinaryImageSampler::resample_image_with_crop_to_image(
        &source, BoundingRect::default(), &mut destination, BoundingRect::new_x_y_w_h(2, 0, 1, 1));
    assert!(destination.get_pixel(0, 1));
    assert_eq!(binary.sample(1, 0, 0, 1), 0);
    assert_eq!(binary.sample(0, 2, 0, 3), 0);
    assert_eq!(binary.sample(0, 1, 2, 0), 0);
    assert_eq!(binary.sample(2, 0, 3, 1), 1);
    assert!(std::panic::catch_unwind(|| binary.sample(0, 2, 1, 3)).is_err());
    let color = ColorImage::new_w_h(1, 1);
    let gray = sampler::GrayscaleSampler::new_with_size(&color, 1);
    assert!(std::panic::catch_unwind(|| gray.sample(0, 0, 2, 2)).is_err());
    let color = ColorImage::new_w_h(2, 2);
    let gray = sampler::GrayscaleSampler::new_with_size(&color, 2);
    assert_eq!(gray.sample(1, 0, 0, 1), 0);
    assert_eq!(gray.sample(0, 2, 0, 3), 0);
    assert_eq!(gray.sample(0, 1, 2, 0), 0);
    assert_eq!(gray.sample(2, 0, 3, 1), 0);
    assert!(std::panic::catch_unwind(|| gray.sample(0, 2, 1, 3)).is_err());
    let gray_large_index = sampler::GrayscaleSampler::new_with_size(&ColorImage::new_w_h(2, 2), 2);
    assert!(std::panic::catch_unwind(|| gray_large_index.sample(0, 1_500_000_000, 1, 1_500_000_001)).is_err());
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned sampler tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex sampler tests failed' }
