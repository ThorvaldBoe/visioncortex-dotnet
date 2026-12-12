$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$snapshot = Join-Path $repoRoot "target\rust-reference\source-$baseline"
$archive = Join-Path $repoRoot "target\rust-reference\source-$baseline.tar"
$build = Join-Path $repoRoot 'target\rust-reference\build'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}
if (-not (Test-Path $snapshot)) {
    New-Item -ItemType Directory -Path (Split-Path $snapshot -Parent) -Force | Out-Null
    git -C $sourceRepo archive --format=tar $baseline --output $archive
    if ($LASTEXITCODE -ne 0) { throw "Could not archive VisionCortex $baseline" }
    New-Item -ItemType Directory -Path $snapshot | Out-Null
    tar -xf $archive -C $snapshot
    if ($LASTEXITCODE -ne 0) { throw "Could not extract VisionCortex $baseline" }
}

$env:CARGO_TARGET_DIR = $build
$lockFile = Join-Path $PSScriptRoot 'Cargo.lock'
if (Test-Path $lockFile) {
    cargo run --locked --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml')
} else {
    cargo run --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml')
}
if ($LASTEXITCODE -ne 0) { throw 'Rust reference harness failed' }
