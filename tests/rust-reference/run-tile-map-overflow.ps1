$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
foreach ($configuration in @('debug', 'release')) {
    $cargoArgs = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'tile-map-overflow')
    if ($configuration -eq 'release') { $cargoArgs = @('run', '--release', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'tile-map-overflow') }
    $fixture = Join-Path $repoRoot "tests\VisionCortex.Tests\Fixtures\TileMap\overflow-$configuration.snap"
    $lines = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned tile-map overflow $configuration oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($args -contains '-UpdateFixture') {
        New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Tile-map overflow differs from $fixture" }
    }
}
Write-Host 'Tile-map construction and empty-grid failures match Rust Debug and Release.'
