param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Color\overflow-release.snap'
$lines = @(& cargo run --release --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin color-overflow-release)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex release overflow cases failed' }
$actual = [string]::Join("`n", $lines) + "`n"
if ($UpdateFixture) {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Output "Updated $fixture from pinned VisionCortex 0.9.3."
    exit 0
}
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw "Pinned release color output differs from $fixture" }
Write-Output 'Pinned release color overflow and average outputs match the fixture.'
