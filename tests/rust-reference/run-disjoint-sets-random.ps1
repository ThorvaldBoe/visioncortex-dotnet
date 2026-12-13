$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\DisjointSets\random-sequences.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin disjoint-sets-random)
if ($LASTEXITCODE -ne 0) { throw 'Pinned randomized disjoint-set oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
if ($args -contains '-UpdateFixture') {
    New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
    exit 0
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw "Randomized disjoint-set results differ from $fixture" }
Write-Host 'All seeded disjoint-set roots and groups match the pinned source.'
