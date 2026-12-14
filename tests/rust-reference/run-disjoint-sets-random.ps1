$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\DisjointSets\random-sequences.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$debugLines = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin disjoint-sets-random)
if ($LASTEXITCODE -ne 0) { throw 'Pinned Debug randomized disjoint-set oracle failed' }
$debugActual = [string]::Join("`n", $debugLines) + "`n"
if ($args -contains '-UpdateFixture') {
    New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $debugActual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($debugActual -cne $expected) { throw "Pinned Debug disjoint-set results differ from $fixture" }
$releaseLines = @(& cargo run --offline --locked --release --quiet --manifest-path $manifest --bin disjoint-sets-random)
if ($LASTEXITCODE -ne 0) { throw 'Pinned Release randomized disjoint-set oracle failed' }
$releaseActual = [string]::Join("`n", $releaseLines) + "`n"
if ($releaseActual -cne $expected) { throw "Pinned Release disjoint-set results differ from $fixture" }
Write-Host 'All seeded Debug/Release disjoint-set roots and groups match the pinned source.'
