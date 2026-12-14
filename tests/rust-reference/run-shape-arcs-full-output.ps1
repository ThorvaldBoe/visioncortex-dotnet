$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Shape\arcs-full-output.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$outputs = [System.Collections.Generic.List[string]]::new()

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest)
    if ($profile -eq 'release') { $arguments += '--release' }
    $arguments += @('--bin', 'shape-arcs-full-output')
    $actual = & cargo @arguments
    if ($LASTEXITCODE -ne 0) { throw "Pinned shape-arcs $profile oracle failed" }
    $outputs.Add(($actual -join "`n") + "`n")
}
$actual = $outputs -join ''

if ($args -contains '-UpdateFixture') {
    New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Host "Updated $fixture"
    exit 0
}

$expected = [System.IO.File]::ReadAllText($fixture)
if ($actual -cne $expected) { throw "Shape arc reference differs from $fixture" }
Write-Host 'Pinned shape arc and approximate circle outputs match in Rust Debug and Release.'
