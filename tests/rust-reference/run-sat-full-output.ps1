$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Sat\full-output.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$actual = cargo run --offline --locked --quiet --manifest-path $manifest --bin sat-full-output
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex summed-area-table oracle failed' }
$actual = ($actual -join "`n") + "`n"

if ($args -contains '-UpdateFixture') {
    New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
    exit 0
}

$expected = [System.IO.File]::ReadAllText($fixture)
if ($actual -cne $expected) { throw "Summed-area-table oracle differs from $fixture" }
Write-Host 'Pinned full summed-area-table output matches the fixture.'
