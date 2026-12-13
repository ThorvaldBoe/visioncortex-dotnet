$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Shape\morphology-full-output.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$debugLines = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin morphology-full-output)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Debug morphology full-output oracle failed' }
$debugActual = [string]::Join("`n", $debugLines) + "`n"

if ($args -contains '-UpdateFixture') {
    New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $debugActual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
}

$expected = [System.IO.File]::ReadAllText($fixture)
if ($debugActual -cne $expected) { throw "Debug morphology oracle differs from $fixture" }
$releaseLines = @(& cargo run --offline --locked --release --quiet --manifest-path $manifest --bin morphology-full-output)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Release morphology full-output oracle failed' }
$releaseActual = [string]::Join("`n", $releaseLines) + "`n"
if ($releaseActual -cne $expected) { throw "Release morphology oracle differs from $fixture" }
Write-Host 'Pinned Debug/Release complete morphology outputs match the fixture.'
