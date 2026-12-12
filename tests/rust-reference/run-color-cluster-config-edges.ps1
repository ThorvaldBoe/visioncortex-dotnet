$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
cargo run --offline --locked --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin color-cluster-config-edges
if ($LASTEXITCODE -ne 0) { throw 'Pinned color-cluster configuration edge cases failed' }
cargo run --offline --locked --release --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin color-cluster-config-edges
if ($LASTEXITCODE -ne 0) { throw 'Pinned color-cluster release configuration edge cases failed' }
