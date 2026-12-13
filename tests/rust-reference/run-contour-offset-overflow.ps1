$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$env:CARGO_TARGET_DIR = Join-Path $repoRoot 'target\rust-reference\build'
cargo run --offline --locked --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin contour-offset-overflow
if ($LASTEXITCODE -ne 0) { throw 'Pinned contour offset Debug overflow behavior failed' }
cargo run --offline --locked --release --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin contour-offset-overflow
if ($LASTEXITCODE -ne 0) { throw 'Pinned contour offset Release wrapping behavior failed' }
