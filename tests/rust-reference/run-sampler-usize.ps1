param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Samplers\usize.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin sampler-usize)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Debug sampler usize oracle failed' }
$lines += @(& cargo run --offline --locked --quiet --release --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin sampler-usize)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex Release sampler usize oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
if ($UpdateFixture) {
    [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    Write-Output "Updated $fixture from pinned VisionCortex 0.9.3."
    exit 0
}
if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw 'Pinned VisionCortex sampler usize oracle differs from its checked-in fixture' }
Write-Output 'Pinned VisionCortex sampler usize Debug/Release oracle matches its fixture.'
