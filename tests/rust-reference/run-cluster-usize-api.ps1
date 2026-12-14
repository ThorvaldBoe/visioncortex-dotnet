$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixtureRoot = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Clusters'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'cluster-usize-api')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned connected-cluster usize oracle failed ($profile)" }
    $actual = [string]::Join("`n", $lines) + "`n"
    $fixture = Join-Path $fixtureRoot "usize-api-$profile.snap"
    if ($args -contains '-UpdateFixture') {
        New-Item -ItemType Directory -Path $fixtureRoot -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Pinned connected-cluster usize output differs from $fixture" }
    }
}

if ($args -contains '-UpdateFixture') { Write-Output 'Updated connected-cluster usize fixtures from VisionCortex 0.9.3.' }
else { Write-Output 'Pinned Debug and Release connected-cluster usize outputs match their fixtures.' }
