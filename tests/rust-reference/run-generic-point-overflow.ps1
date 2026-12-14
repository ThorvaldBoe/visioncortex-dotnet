param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'

function Run-Oracle([switch]$Release) {
    $fixtureName = if ($Release) { 'generic-point-overflow-release.snap' } else { 'generic-point-overflow-debug.snap' }
    $fixture = Join-Path $repoRoot (Join-Path 'tests\VisionCortex.Tests\Fixtures\Points' $fixtureName)
    $cargoArgs = @('run', '--offline', '--locked', '--quiet', '--manifest-path', (Join-Path $PSScriptRoot 'Cargo.toml'))
    if ($Release) { $cargoArgs += '--release' }
    $cargoArgs += @('--bin', 'generic-point-overflow')
    $lines = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex generic point overflow oracle failed ($fixtureName)" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($UpdateFixture) {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        Write-Output "Updated $fixture from pinned VisionCortex 0.9.3."
        return
    }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Pinned VisionCortex generic point overflow output differs from $fixture" }
    Write-Output "Pinned VisionCortex generic point overflow output matches $fixtureName."
}

New-Item -ItemType Directory -Path (Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Points') -Force | Out-Null
Run-Oracle
Run-Oracle -Release
