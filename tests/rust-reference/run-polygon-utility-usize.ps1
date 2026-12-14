param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Polygon\utility-usize.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin polygon-utility-usize)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex polygon usize oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
if ($UpdateFixture) {
    [System.IO.File]::WriteAllText($fixture, $actual, $utf8NoBom)
    Write-Output "Updated $fixture from pinned VisionCortex 0.9.3."
    exit 0
}
if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture" }
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw 'Pinned VisionCortex polygon usize oracle differs from its checked-in fixture' }
Write-Output 'Pinned VisionCortex polygon usize oracle matches its checked-in fixture.'
