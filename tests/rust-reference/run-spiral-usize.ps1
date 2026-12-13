$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Paths\spiral-usize.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin spiral-usize)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex debug spiral usize oracle failed' }
$lines += @(& cargo run --offline --locked --quiet --release --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin spiral-usize)
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex release spiral usize oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture" }
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw 'Pinned VisionCortex spiral usize oracle differs from its fixture' }
Write-Output 'Pinned VisionCortex spiral usize Debug/Release oracle matches its fixture.'
