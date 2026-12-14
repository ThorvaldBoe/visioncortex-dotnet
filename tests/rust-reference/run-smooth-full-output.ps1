$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Spline\smooth-full-output.snap'
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$debugLines = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin smooth-full-output)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Debug smoothing and fit oracle failed' }
$debugActual = [string]::Join("`n", $debugLines) + "`n"
if ($args -contains '-UpdateFixture') {
    [System.IO.File]::WriteAllText($fixture, $debugActual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($debugActual -cne $expected) { throw "Pinned Debug smoothing output differs from $fixture" }
$releaseLines = @(& cargo run --offline --locked --release --quiet --manifest-path $manifest --bin smooth-full-output)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Release smoothing and fit oracle failed' }
$releaseActual = [string]::Join("`n", $releaseLines) + "`n"
if ($releaseActual -cne $expected) { throw "Pinned Release smoothing output differs from $fixture" }
Write-Host 'Pinned Debug/Release smoothing and fit outputs match the fixture.'
