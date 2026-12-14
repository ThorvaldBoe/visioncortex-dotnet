$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\statistics'
$sourceFile = Join-Path $targetRoot 'statistic.rs'
$wrapperFile = Join-Path $targetRoot 'statistics_reference.rs'
$testExecutable = Join-Path $targetRoot 'statistic-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/statistic.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read statistic.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
#![allow(dead_code)]

#[path = "statistic.rs"]
mod statistic;

use statistic::{SampleStatBuilder, SimpleStatBuilder};
use std::collections::HashMap;
use std::panic::{catch_unwind, AssertUnwindSafe};

#[test]
#[should_panic]
fn simple_sum_overflow_panics_in_debug() {
    let mut builder = SimpleStatBuilder::new();
    for _ in 0..46_341 { builder.add(46_340); }
    builder.add(46_340);
}

#[test]
#[should_panic]
fn simple_square_overflow_panics_in_debug() {
    SimpleStatBuilder::new().add(46_341);
}

#[test]
#[should_panic]
fn median_overflow_panics_in_debug() {
    SampleStatBuilder::median(&[i32::MAX, i32::MAX]);
}

#[test]
#[should_panic]
fn median_frequency_overflow_panics_in_debug() {
    let histogram = HashMap::from([(1, i32::MAX), (2, 1)]);
    SampleStatBuilder::median_frequency(&[1, 2], &histogram);
}

#[test]
fn percentile_uses_current_sequence_order_and_pins_out_of_range_failures() {
    let mut builder = SampleStatBuilder::new();
    builder.add(9); builder.add(1); builder.add(5);
    assert_eq!(builder.percentile(0), 9);
    assert_eq!(builder.percentile(50), 1);
    builder.build();
    assert_eq!(builder.percentile(0), 1);
    assert_eq!(builder.percentile(50), 5);
    assert_eq!(builder.percentile(99), 9);
    assert!(catch_unwind(AssertUnwindSafe(|| builder.percentile(100))).is_err());
    assert!(catch_unwind(AssertUnwindSafe(|| builder.percentile(u32::MAX))).is_err());
    assert_eq!(SampleStatBuilder::new().percentile(u32::MAX), 0);
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned statistics tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex statistics tests failed' }
