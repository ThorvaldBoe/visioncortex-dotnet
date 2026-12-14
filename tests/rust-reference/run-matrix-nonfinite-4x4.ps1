$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixtureDirectory = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Matrix'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
if ($args -contains '-UpdateFixture') { New-Item -ItemType Directory -Path $fixtureDirectory -Force | Out-Null }

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'matrix-nonfinite-4x4')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned $profile 4x4 matrix oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    $fixture = Join-Path $fixtureDirectory "nonfinite-4x4-$profile.snap"
    if ($args -contains '-UpdateFixture') {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Pinned $profile 4x4 matrix output differs from $fixture" }
    }
}

if ($args -contains '-UpdateFixture') {
    Write-Host "Updated pinned Debug and Release 4x4 matrix fixtures in $fixtureDirectory"
} else {
    Write-Host 'Pinned Debug and Release 4x4 nonfinite matrix outputs match their fixtures.'
}
