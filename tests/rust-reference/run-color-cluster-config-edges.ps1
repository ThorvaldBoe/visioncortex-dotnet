param([switch]$UpdateFixture)
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
$manifest = Join-Path $PSScriptRoot 'Cargo.toml'
$debugOutput = @(& cargo run --offline --locked --quiet --manifest-path $manifest --bin color-cluster-config-edges)
if ($LASTEXITCODE -ne 0) { throw 'Pinned color-cluster configuration edge cases failed' }
$releaseOutput = @(& cargo run --offline --locked --quiet --release --manifest-path $manifest --bin color-cluster-config-edges)
if ($LASTEXITCODE -ne 0) { throw 'Pinned color-cluster release configuration edge cases failed' }
$nativeLines = @($debugOutput + $releaseOutput | Where-Object { ([string]$_).StartsWith('empty-native|',[System.StringComparison]::Ordinal) })
if ($nativeLines.Count -ne 6) { throw "Expected six native empty-image cluster outputs, found $($nativeLines.Count)" }
$actual = [string]::Join("`n",$nativeLines) + "`n"
$fixture = Join-Path $repoRoot 'tests\VisionCortex.Tests\Fixtures\ColorClusters\native-empty-dimensions.snap'
if ($UpdateFixture) {
    [System.IO.File]::WriteAllText($fixture,$actual,[System.Text.UTF8Encoding]::new($false))
    Write-Output "Updated $fixture from pinned VisionCortex 0.9.3."
} else {
    $expected = [System.IO.File]::ReadAllText($fixture).Replace("`r`n","`n")
    if ($actual -cne $expected) { throw 'Pinned native empty-image color-cluster outputs differ from their fixture.' }
    Write-Output 'Pinned Debug/Release native empty-image color-cluster outputs match their fixture.'
}
