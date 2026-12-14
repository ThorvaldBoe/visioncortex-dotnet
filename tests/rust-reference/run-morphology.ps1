$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\morphology'
$sourceFile = Join-Path $targetRoot 'morphology.rs'
$wrapperFile = Join-Path $targetRoot 'morphology_reference.rs'
$testExecutable = Join-Path $targetRoot 'morphology-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/shape/morphology.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read shape/morphology.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
#![allow(dead_code)]

use std::fmt;

#[derive(Clone, Default)]
pub struct BinaryImage { pixels: Vec<bool>, pub width: usize, pub height: usize }
impl BinaryImage {
    pub fn new_w_h(width: usize, height: usize) -> Self { Self { pixels: vec![false; width * height], width, height } }
    pub fn get_pixel(&self, x: usize, y: usize) -> bool { self.pixels[y * self.width + x] }
    pub fn set_pixel(&mut self, x: usize, y: usize, value: bool) { self.pixels[y * self.width + x] = value; }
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
        for y in 0..self.height { for x in 0..self.width { write!(output, "{}", if self.get_pixel(x, y) { '*' } else { '-' })?; } writeln!(output)?; }
        Ok(())
    }
}

#[path = "morphology.rs"]
mod morphology;

#[test]
fn empty_dimensions_and_excessive_depth_match_pinned_edge_behavior() {
    for (width, height) in [(0, 0), (0, 3), (3, 0)] {
        let image = BinaryImage::new_w_h(width, height);
        let result = morphology::erode_interior(&image, usize::MAX);
        assert_eq!(result.width, width);
        assert_eq!(result.height, height);
        assert_eq!(result.to_string(), "\n".repeat(height));
    }

    let image = BinaryImage::from_string("*****\n*****\n*****\n*****\n*****\n");
    assert_eq!(morphology::erode_interior(&image, usize::MAX).to_string(), image.to_string());
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned morphology tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex morphology tests failed' }
