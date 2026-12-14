param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\ShapeEncoding\oversize-encoder.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$expected = $null
foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', (Join-Path $PSScriptRoot 'Cargo.toml'), '--bin', 'shape-encoding-oversize')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex oversize shape-encoding $profile oracle failed" }
    $actual = [System.String]::Join("`n", $lines) + "`n"
    if ($UpdateFixture -and $profile -eq 'debug') {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        $expected = $actual
    } elseif ($expected -eq $null) {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    }
    if ($actual -cne $expected) { throw "Pinned VisionCortex oversize shape-encoding $profile output differs from $fixture" }
}
if ($UpdateFixture) {
    Write-Host "Updated $fixture from Debug output; pinned Debug and Release outputs match."
} else {
    Write-Host 'Pinned Debug and Release VisionCortex oversize shape-encoding outputs match their fixture.'
}
