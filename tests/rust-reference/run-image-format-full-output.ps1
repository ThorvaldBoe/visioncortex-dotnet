param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Images\format-seeded.snap'

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'image-format-full-output')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments 2>$null)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile VisionCortex color/binary format cases failed" }
    $actual = [string]::Join("`n", $lines) + "`n"

    if ($UpdateFixture -and $profile -eq 'debug') {
        New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    }
    if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Pinned $profile VisionCortex color/binary format oracle differs from its checked-in fixture" }
}
Write-Host 'Pinned Debug and Release color/binary format outputs match the fixture.'
