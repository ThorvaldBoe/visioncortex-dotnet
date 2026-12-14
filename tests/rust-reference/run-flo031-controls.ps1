param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\Spline\flo031-controls.snap'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$debugLines = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin flo031-controls)
if ($LASTEXITCODE -ne 0) { throw 'Pinned flo_curves 0.3.1 Debug control-point oracle failed' }
$debugActual = [string]::Join("`n", $debugLines) + "`n"
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
if ($UpdateFixture) {
    New-Item -ItemType Directory -Path (Split-Path $fixture -Parent) -Force | Out-Null
    [System.IO.File]::WriteAllText($fixture, $debugActual, $utf8NoBom)
    Write-Output "Updated $fixture from the pinned VisionCortex 0.9.3 / flo_curves 0.3.1 oracle."
}
if (-not (Test-Path -LiteralPath $fixture)) { throw "Missing oracle fixture $fixture; use -UpdateFixture to create it from the pinned source." }
$expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
if ($debugActual -cne $expected) { throw 'Pinned flo_curves 0.3.1 Debug control-point oracle differs from its checked-in fixture' }
$releaseLines = @(& cargo run --offline --locked --quiet --release --manifest-path $manifest --bin flo031-controls)
if ($LASTEXITCODE -ne 0) { throw 'Pinned flo_curves 0.3.1 Release control-point oracle failed' }
$releaseActual = [string]::Join("`n", $releaseLines) + "`n"
if ($releaseActual -cne $expected) { throw 'Pinned flo_curves 0.3.1 Release control-point oracle differs from its checked-in fixture' }
Write-Output 'Pinned flo_curves 0.3.1 Debug/Release control-point and fit-edge outputs match their checked-in fixture.'
