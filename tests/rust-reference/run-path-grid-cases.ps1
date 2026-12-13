$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Paths\grid-cases.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin path-grid-cases)
if ($LASTEXITCODE -ne 0) { throw 'Pinned exhaustive 3x3 path and contour oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
if ($args -contains '-UpdateFixture') {
    New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
    exit 0
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw "Exhaustive 3x3 paths or contour failures differ from $fixture" }
Write-Host 'All exhaustive 3x3 and seeded larger masks match the pinned path and compound-contour outputs.'
