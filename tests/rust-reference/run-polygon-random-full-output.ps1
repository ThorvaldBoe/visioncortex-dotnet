$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixtureDirectory = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Polygon'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$update = $args -contains '-UpdateFixture'

foreach ($profile in @('debug', 'release')) {
    $fixtureName = if ($profile -eq 'debug') { 'random-triangulations.snap' } else { 'random-triangulations-release.snap' }
    $fixture = Join-Path $fixtureDirectory $fixtureName
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'polygon-random-full-output')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile random polygon triangulation oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($update) {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        $expected = $actual
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    }
    if ($actual -cne $expected) { throw "Pinned $profile triangulation output differs from $fixture" }
}
Write-Host 'Pinned Debug and Release random and high-vertex triangulation outputs match their profile fixtures.'
