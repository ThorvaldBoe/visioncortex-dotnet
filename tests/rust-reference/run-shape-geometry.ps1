param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

function Run-Oracle([switch]$Release) {
    $fixtureName = if ($Release) { 'full-output-release.snap' } else { 'full-output.snap' }
    $fixture = Join-Path $repoRoot (Join-Path 'tests\VisionCortex.Tests\Fixtures\ShapeGeometry' $fixtureName)
    $cargoArgs = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest)
    if ($Release) { $cargoArgs += '--release' }
    $cargoArgs += @('--bin', 'shape-geometry')
    $lines = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex shape geometry oracle failed ($fixtureName)" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($UpdateFixture) {
        New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, $utf8NoBom)
        Write-Output "Updated $fixture from the pinned VisionCortex 0.9.3 source."
        return
    }
    if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Pinned VisionCortex shape geometry oracle differs from $fixture" }
    Write-Output "Pinned VisionCortex shape geometry oracle matches $fixtureName."
}

Run-Oracle
Run-Oracle -Release
