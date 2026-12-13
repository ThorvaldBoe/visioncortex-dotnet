param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Paths\compound-contours.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'compound-contours')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile VisionCortex compound contour cases failed" }
    $actual = [string]::Join("`n", $lines) + "`n"

    if ($UpdateFixture -and $profile -eq 'debug') {
        New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Pinned $profile compound contour outputs differ from $fixture" }
}
Write-Host 'Pinned Debug and Release compound contour outputs match the fixture.'
