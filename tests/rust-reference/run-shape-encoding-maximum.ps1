$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\ShapeEncoding\maximum-supported.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'shape-encoding-maximum')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile VisionCortex maximum shape-encoding case failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($actual -cne $expected) { throw "Pinned $profile maximum shape-encoding output differs from $fixture" }
}
Write-Host 'Pinned Debug and Release maximum shape-encoding bits and decoded pixels match the fixture.'
