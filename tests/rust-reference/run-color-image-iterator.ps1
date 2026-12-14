$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin color-image-iterator)
if ($LASTEXITCODE -ne 0) { throw 'Pinned ColorImage iterator oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Images\color-image-iterator.snap'
if ($args -contains '-UpdateFixture') {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
} else {
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "ColorImage iterator differs from $fixture" }
}
Write-Host 'ColorImage iterator matches the exact Rust baseline.'
