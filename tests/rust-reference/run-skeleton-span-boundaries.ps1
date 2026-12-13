$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Skeleton\span-boundaries.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$actualLines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin skeleton-span-boundaries)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex skeleton span-boundary oracle failed' }
$actual = [string]::Join("`n", $actualLines) + "`n"
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
if ($args -contains '-UpdateFixture') {
    [System.IO.File]::WriteAllText($fixture, $actual, $utf8NoBom)
    Write-Host "Updated $fixture"
} else {
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw 'Pinned VisionCortex skeleton span-boundary output differs from its fixture' }
    Write-Host 'Pinned maximum-span skeleton masks and statistics match their fixture.'
}
