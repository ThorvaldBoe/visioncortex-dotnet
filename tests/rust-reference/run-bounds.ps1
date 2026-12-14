$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\bounds'
$boundsFile = Join-Path $targetRoot 'bound.rs'
$setsFile = Join-Path $targetRoot 'disjoint_sets.rs'
$wrapperFile = Join-Path $targetRoot 'bounds_reference.rs'
$testExecutable = Join-Path $targetRoot 'bounds-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$bounds = git -C $sourceRepo show "${baseline}:src/bound.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read bound.rs from VisionCortex $baseline" }
$sets = git -C $sourceRepo show "${baseline}:src/disjoint_sets.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read disjoint_sets.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $boundsFile -Value $bounds -Encoding utf8
Set-Content -LiteralPath $setsFile -Value $sets -Encoding utf8

@'
#![allow(dead_code)]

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
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned bound tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex bound tests failed' }
