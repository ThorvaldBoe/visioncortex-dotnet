param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\TileMap\tile-map-full-output.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$debugLines = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin tile-map-full-output)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Debug TileMap output failed' }
$debugActual = [string]::Join("`n", $debugLines) + "`n"
if ($UpdateFixture) {
    [System.IO.File]::WriteAllText($fixture, $debugActual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($debugActual -cne $expected) { throw "Pinned Debug TileMap output differs from $fixture`nExpected:`n$expected`nActual:`n$debugActual" }
$releaseLines = @(& cargo run --offline --locked --release --quiet --manifest-path $manifest --bin tile-map-full-output)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Release TileMap output failed' }
$releaseActual = [string]::Join("`n", $releaseLines) + "`n"
if ($releaseActual -cne $expected) { throw "Pinned Release TileMap output differs from $fixture`nExpected:`n$expected`nActual:`n$releaseActual" }
Write-Host 'Pinned Debug/Release TileMap outputs match the fixture.'
