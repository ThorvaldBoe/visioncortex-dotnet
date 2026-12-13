param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\TileMap\tile-map-full-output.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$actual = cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin tile-map-full-output
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex randomized TileMap output failed' }
$actual = ($actual -join "`n") + "`n"
if ($UpdateFixture) {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
    exit 0
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw "Pinned TileMap output differs from $fixture`nExpected:`n$expected`nActual:`n$actual" }
Write-Host 'Pinned TileMap outputs match the fixture.'
