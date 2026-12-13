param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\ShapeEncoding\oversize-encoder.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin shape-encoding-oversize)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex oversize shape-encoding oracle failed' }
$actual = [System.String]::Join("`n", $lines) + "`n"
if ($UpdateFixture) {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture from the pinned VisionCortex 0.9.3 source."
    exit 0
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw "Pinned VisionCortex oversize shape-encoding output differs from $fixture" }
Write-Host 'Pinned VisionCortex oversize shape-encoding output matches its fixture.'
