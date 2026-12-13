$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin point-f64-equality)
if ($LASTEXITCODE -ne 0) { throw 'Pinned PointF64 equality oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Points\f64-equality.snap'
if ($args -contains '-UpdateFixture') {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
} else {
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "PointF64 equality differs from $fixture" }
}
Write-Host 'PointF64 equality matches the exact Rust baseline.'
