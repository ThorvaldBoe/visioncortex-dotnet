$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\ShapeEncoding\parser-edges.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$update = $args -contains '-UpdateFixture'

foreach ($profile in @('debug', 'release')) {
    $arguments = @('run', '--offline', '--locked', '--quiet', '--manifest-path', (Join-Path $PSScriptRoot 'Cargo.toml'), '--bin', 'shape-encoding-failures')
    if ($profile -eq 'release') { $arguments += '--release' }
    $lines = @(& cargo @arguments)
    if ($LASTEXITCODE -ne 0) { throw "Pinned VisionCortex shape-encoding $profile edge cases failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    if ($update -and $profile -eq 'debug') {
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
        $expected = $actual
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
    }
    if ($actual -cne $expected) { throw "Pinned shape-encoding $profile edge output differs from its fixture" }
}
Write-Host 'Pinned Debug and Release shape-encoding edge outputs match their fixture.'
