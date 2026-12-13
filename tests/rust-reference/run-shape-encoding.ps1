$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\ShapeEncoding\full-output.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$update = $args -contains '-UpdateFixture'

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', $manifest, '--bin', 'shape-encoding')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex shape-encoding $profile oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($update -and $profile -eq 'debug') {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        $expected = $actual
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    }
    if ($actual -cne $expected) { throw "Pinned shape-encoding $profile output differs from $fixture" }
}
Write-Host 'Pinned Debug and Release shape-encoding full outputs match their fixture.'
