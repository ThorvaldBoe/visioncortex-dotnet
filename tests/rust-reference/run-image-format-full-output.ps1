param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Images\format-seeded.snap'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin image-format-full-output 2>$null)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex color/binary format cases failed' }
$actual = [string]::Join("`n", $lines) + "`n"
if ($UpdateFixture) {
    New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Output "Updated $fixture from the pinned VisionCortex 0.9.3 source."
    exit 0
}
if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw 'Pinned VisionCortex color/binary format oracle differs from its checked-in fixture' }
Write-Output 'Pinned VisionCortex color/binary format oracle matches its checked-in fixture.'
