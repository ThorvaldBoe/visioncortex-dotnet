$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
cargo run --release --offline --locked --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin color-overflow-release
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex release overflow cases failed' }
