$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$updateFixture = $args -contains '-UpdateFixture'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
foreach ($configuration in @('debug', 'release')) {
    $cargoArgs = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'color-random')
    if ($configuration -eq 'release') { $cargoArgs = @('run', '--release', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'color-random') }
    $fixture = Join-Path $repoRoot "tests\VisionCortex.Tests\Fixtures\Color\random-$configuration.snap"
    $lines = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned randomized color arithmetic $configuration oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($updateFixture) {
        New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Randomized color arithmetic differs from $fixture" }
    }
}
Write-Host 'Seeded ColorI32 operations match the pinned Rust Debug and Release outputs.'
