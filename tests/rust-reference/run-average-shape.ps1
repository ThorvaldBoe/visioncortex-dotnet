param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\AverageShape\full-output.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'average-shape')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile VisionCortex AverageShape oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"

    if ($UpdateFixture -and $profile -eq 'debug') {
        New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    }
    if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Pinned $profile VisionCortex AverageShape output differs from its fixture" }
}
Write-Output 'Pinned Debug and Release VisionCortex AverageShape outputs match the fixture.'
