$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixtureRoot = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Skeleton'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$update = $args -contains '-UpdateFixture'

foreach ($profile in @(@{ Name = 'debug'; Args = @() }, @{ Name = 'release'; Args = @('--release') })) {
    $cargoArgs = @('run', '--offline', '--locked', '--quiet'); if ($profile.Name -eq 'release') { $cargoArgs += '--release' }; $cargoArgs += @('--manifest-path', $manifest, '--bin', 'skeleton-empty-dimensions'); $actualLines = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex skeleton empty-dimension $($profile.Name) oracle failed" }
    $actual = [string]::Join("`n", $actualLines) + "`n"
    $fixture = Join-Path $fixtureRoot "empty-dimensions-$($profile.Name).snap"
    if ($update) {
        New-Item -ItemType Directory -Path $fixtureRoot -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        Write-Host "Updated $fixture"
        continue
    }
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    if ($actual -cne $expected) { throw "Skeleton empty-dimension oracle differs from $fixture" }
}
if (-not $update) { Write-Host 'Pinned Debug and Release skeleton empty-dimension outputs match their fixtures.' }
