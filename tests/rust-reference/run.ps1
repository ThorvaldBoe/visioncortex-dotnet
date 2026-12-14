$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$floRepo = 'C:\Code\rust-library-ports\upstream\flo_curves'
$floBaseline = '7c051879b42c8ac2d7a63cd3214129af42a9fc58'
$snapshot = Join-Path $repoRoot "target\rust-reference\source-$baseline"
$archive = Join-Path $repoRoot "target\rust-reference\source-$baseline.tar"
$floSnapshot = Join-Path $repoRoot "target\rust-reference\flo_curves-$floBaseline"
$floArchive = Join-Path $repoRoot "target\rust-reference\flo_curves-$floBaseline.tar"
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

# Git archives preserve the committed LF snapshots, but Windows extraction can
# materialize CRLF. The Rust snapshot formatter emits LF, so canonicalize only
# the ignored archive's fixture copies before running the exact pinned tests.
$paritySnapshots = Join-Path $snapshot 'tests\parity'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
if (Test-Path $paritySnapshots) {
    foreach ($fixture in Get-ChildItem -LiteralPath $paritySnapshots -Filter '*.snap' -File) {
        $contents = [System.IO.File]::ReadAllText($fixture.FullName)
        if ($contents.Contains("`r`n")) {
            [System.IO.File]::WriteAllText($fixture.FullName, $contents.Replace("`r`n", "`n"), $utf8NoBom)
        }
    }
}
if (-not (Test-Path (Join-Path $floRepo '.git'))) {
    throw "flo_curves full clone not found at $floRepo"
}
if (-not (Test-Path $floSnapshot)) {
    New-Item -ItemType Directory -Path (Split-Path $floSnapshot -Parent) -Force | Out-Null
    git -C $floRepo archive --format=tar $floBaseline --output $floArchive
    if ($LASTEXITCODE -ne 0) { throw "Could not archive flo_curves $floBaseline" }
    New-Item -ItemType Directory -Path $floSnapshot | Out-Null
    tar -xf $floArchive -C $floSnapshot
    if ($LASTEXITCODE -ne 0) { throw "Could not extract flo_curves $floBaseline" }
}

$env:CARGO_TARGET_DIR = $build
$sourceManifest = Join-Path $snapshot 'Cargo.toml'
$floSource = $floSnapshot.Replace('\', '/')
$floPatch = 'patch.crates-io.flo_curves.path="' + $floSource + '"'
cargo test --offline --manifest-path $sourceManifest --config $floPatch
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex 0.9.3 Rust test suite failed' }

$lockFile = Join-Path $PSScriptRoot 'Cargo.lock'
if (Test-Path $lockFile) {
    cargo run --offline --locked --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin visioncortex-rust-reference
} else {
    cargo run --offline --manifest-path (Join-Path $PSScriptRoot 'Cargo.toml') --bin visioncortex-rust-reference
}
if ($LASTEXITCODE -ne 0) { throw 'Rust reference harness failed' }
