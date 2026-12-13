$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixtureRoot = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Paths'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$update = $args -contains '-UpdateFixture'

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', (Join-Path $PSScriptRoot 'Cargo.toml'), '--bin', 'compound-path-failures')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex compound-path $profile oracle failed" }
    $fixture = Join-Path $fixtureRoot "compound-path-failures-$profile.snap"
    $actualOutput = [string]::Join("`n", $lines) + "`n"
    if ($update) {
        [System.IO.Directory]::CreateDirectory($fixtureRoot) | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actualOutput, [System.Text.UTF8Encoding]::new($false))
    } elseif ($actualOutput -cne [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")) {
        throw "Pinned compound-path $profile failures differ from their fixture"
    }
}
if ($update) { Write-Host "Updated pinned Debug and Release compound-path fixtures in $fixtureRoot" }
else { Write-Host 'Pinned Debug and Release compound-path return and panic outcomes match their fixtures.' }
