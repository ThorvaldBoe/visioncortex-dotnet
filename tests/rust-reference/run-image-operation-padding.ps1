$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$expected = @(
    'empty-vs-negative count=16 bytes=[ff,ff]'
    'one-pixel-vs-negative count=16 bytes=[ff,ff]'
) -join "`n"
$expected += "`n"

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'image-operation-padding')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile VisionCortex packed image operation cases failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($actual -cne $expected) { throw "Pinned $profile packed image operation summary differs" }
}
Write-Host 'Pinned Debug and Release packed image operation outputs match.'
