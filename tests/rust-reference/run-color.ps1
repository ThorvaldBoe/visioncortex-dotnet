$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\color'
$sourceFile = Join-Path $targetRoot 'color.rs'
$wrapperFile = Join-Path $targetRoot 'color_reference.rs'
$testExecutable = Join-Path $targetRoot 'color-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/color.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read color.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
#![allow(dead_code)]

#[path = "color.rs"]
mod color;

use color::{Color, ColorI32, ColorSum};

#[test]
fn hsv_dominant_channels_and_achromatic_values() {
    let cases = [
        (Color::new(255, 0, 0), 0.0),
        (Color::new(255, 128, 0), 128.0 / 1530.0),
        (Color::new(255, 0, 128), 701.0 / 765.0),
        (Color::new(128, 255, 0), 191.0 / 765.0),
        (Color::new(0, 255, 128), 319.0 / 765.0),
        (Color::new(0, 128, 255), 446.0 / 765.0),
        (Color::new(128, 0, 255), 574.0 / 765.0),
        (Color::new(0, 0, 0), 0.0),
        (Color::new(64, 64, 64), 0.0),
    ];
    for (rgb, hue) in cases {
        let hsv = rgb.to_hsv();
        assert!((hsv.h - hue).abs() < 1e-12, "{:?}: {:?}", rgb, hsv);
    }
}

#[test]
fn all_palette_colors_and_eight_value_wraparound() {
    let expected = [
        (216, 51, 74), (255, 232, 96), (160, 212, 104), (72, 207, 173),
        (79, 193, 233), (93, 156, 236), (128, 103, 183), (172, 146, 236),
    ];
    for (index, (r, g, b)) in expected.iter().copied().enumerate() {
        assert_eq!(Color::get_palette_color(index), Color::new(r, g, b));
        assert_eq!(Color::get_palette_color(index + 8), Color::new(r, g, b));
    }
}

#[test]
fn color_sum_accumulates_merges_and_truncates_average() {
    let mut sum = ColorSum::new();
    sum.add(&Color::new_rgba(1, 4, 9, 0));
    sum.add(&Color::new_rgba(4, 5, 8, 255));
    assert_eq!(sum.average(), Color::new_rgba(2, 4, 8, 127));
    let mut other = ColorSum::new();
    other.add(&Color::new_rgba(8, 1, 2, 3));
    sum.merge(&other);
    assert_eq!(sum.average(), Color::new_rgba(4, 3, 6, 86));
    sum.unmerge(&other);
    sum.sub(&Color::new_rgba(4, 5, 8, 255));
    assert_eq!(sum.average(), Color::new_rgba(1, 4, 9, 0));
}

#[test]
#[should_panic]
fn empty_color_sum_average_panics() {
    ColorSum::new().average();
}

#[test]
#[should_panic]
fn color_sum_underflow_panics_in_debug() {
    ColorSum::new().sub(&Color::new(1, 0, 0));
}

#[test]
#[should_panic]
fn color_integer_add_overflow_panics_in_debug() {
    ColorI32 { r: i32::MAX, g: 0, b: 0 }.add(&ColorI32 { r: 1, g: 0, b: 0 });
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned color tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex color tests failed' }
