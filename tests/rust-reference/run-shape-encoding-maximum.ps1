$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
cargo run --offline --locked --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin shape-encoding-maximum
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex maximum shape-encoding case failed' }
