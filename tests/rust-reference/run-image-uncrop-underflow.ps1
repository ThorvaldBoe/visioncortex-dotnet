$ErrorActionPreference = 'Stop'
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$updateFixture = $args -contains '-UpdateFixture'
foreach ($configuration in @('debug', 'release')) {
    $cargoArgs = @('run','--offline','--locked','--quiet','--manifest-path',$manifest,'--bin','image-uncrop-underflow')
    if ($configuration -eq 'release') { $cargoArgs = @('run','--release','--offline','--locked','--quiet','--manifest-path',$manifest,'--bin','image-uncrop-underflow') }
    $lines = @(& cargo @cargoArgs)
    if ($LASTEXITCODE -ne 0) { throw "Pinned image uncrop $configuration oracle failed" }
    $actual = [string]::Join("`n", $lines) + "`n"
    $fixture = Join-Path $repoRoot "tests\VisionCortex.Tests\Fixtures\Images\uncrop-underflow-$configuration.snap"
    if ($updateFixture) {
        New-Item -ItemType Directory -Path (Split-Path $fixture) -Force | Out-Null
        [System.IO.File]::WriteAllText($fixture, $actual, [System.Text.UTF8Encoding]::new($false))
    } else {
        $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n", "`n")
        if ($actual -cne $expected) { throw "Image uncrop output differs from $fixture" }
    }
}
Write-Host 'Pinned BinaryImage::uncrop underflow behavior matches Rust Debug and Release.'
