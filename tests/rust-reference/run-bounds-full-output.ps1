param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'

function Run-Oracle([switch]$Release) {
    $fixtureName = if ($Release) { 'full-output-release.snap' } else { 'full-output.snap' }
    $fixture = Join-Path $repoRoot (Join-Path 'tests\VisionCortex.Tests\Fixtures\Bounds' $fixtureName)
    $cargoArgs = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest)
    if ($Release) { $cargoArgs += '--release' }
    $cargoArgs += @('--bin', 'bounds-full-output')
    $actual = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex bounds oracle failed ($fixtureName)" }
    $actual = [string]::Join("`n", $actual) + "`n"
    if ($UpdateFixture) {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        Write-Host "Updated $fixture"
        return
    }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Bounds oracle differs from $fixture`nExpected:`n$expected`nActual:`n$actual" }
    Write-Host "Pinned bounds output matches $fixtureName."
}

Run-Oracle
Run-Oracle -Release
