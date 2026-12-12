param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Spline\flo031-controls.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$lines = @(& cargo run --offline --locked --quiet --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin flo031-controls)
if ($LASTEXITCODE -ne 0) { throw 'Pinned flo_curves 0.3.1 control-point oracle failed' }
$actual = [string]::Join("`n", $lines) + "`n"
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
if ($UpdateFixture) {
    New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $actual, $utf8NoBom)
    Write-Output "Updated $fixture from the pinned VisionCortex 0.9.3 / flo_curves 0.3.1 oracle."
    exit 0
}
if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($actual -cne $expected) { throw 'Pinned flo_curves 0.3.1 control-point oracle differs from its checked-in fixture' }
Write-Output 'Pinned flo_curves 0.3.1 control-point oracle matches its checked-in fixture.'
