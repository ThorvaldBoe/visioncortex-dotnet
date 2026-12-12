param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Skeleton\skeleton-significance.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin skeleton-significance)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex skeleton/significance oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
if ($UpdateFixture) {
    New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $actual, $utf8NoBom)
    Write-Output "Updated $fixture from the pinned VisionCortex 0.9.3 source."
    exit 0
}
if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw 'Pinned VisionCortex skeleton/significance oracle differs from its checked-in fixture' }
Write-Output 'Pinned VisionCortex skeleton/significance oracle matches its checked-in fixture.'
