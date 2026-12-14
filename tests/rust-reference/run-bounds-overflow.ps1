param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'

function Run-Oracle([switch]$Release) {
    $fixtureName = if ($Release) { 'overflow-release.snap' } else { 'overflow-debug.snap' }
    $fixture = Join-Path $repoRoot (Join-Path 'tests\VisionCortex.Tests\Fixtures\Bounds' $fixtureName)
    $cargoArgs = @('run', '--offline', '--locked', '--quiet', '--manifest-path', (Join-Path $PSScriptRoot 'Cargo.toml'))
    if ($Release) { $cargoArgs += '--release' }
    $cargoArgs += @('--bin', 'bounds-overflow')
    $lines = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex bounds overflow oracle failed ($fixtureName)" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($UpdateFixture) {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        Write-Output "Updated $fixture from pinned VisionCortex 0.9.3."
        return
    }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Pinned VisionCortex bounds overflow output differs from $fixture" }
    Write-Output "Pinned VisionCortex bounds overflow output matches $fixtureName."
}

Run-Oracle
Run-Oracle -Release
