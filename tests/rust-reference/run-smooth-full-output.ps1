$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Spline\smooth-full-output.snap'
$actualLines = @(cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin smooth-full-output)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex smoothing and fit oracle failed' }
$actual = [string]::Join("`n", $actualLines) + "`n"
if ($args -contains '-UpdateFixture') {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
    exit 0
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw "Pinned smoothing output differs from $fixture" }
Write-Host 'Pinned smoothing and fit outputs match the fixture.'
