$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$sourceRepo = 'C:\Code\rust-library-ports\upstream\visioncortex'
$baseline = '0062088c89645aac76c00e066deb7e8f53980dd7'
$targetRoot = Join-Path $repoRoot 'target\rust-reference\tile-map'
$sourceFile = Join-Path $targetRoot 'tile_map.rs'
$wrapperFile = Join-Path $targetRoot 'tile_map_reference.rs'
$testExecutable = Join-Path $targetRoot 'tile-map-tests.exe'

if (-not (Test-Path (Join-Path $sourceRepo '.git'))) {
    throw "VisionCortex full clone not found at $sourceRepo"
}

New-Item -ItemType Directory -Path $targetRoot -Force | Out-Null
$source = git -C $sourceRepo show "${baseline}:src/tile_map.rs"
if ($LASTEXITCODE -ne 0) { throw "Could not read tile_map.rs from VisionCortex $baseline" }
Set-Content -LiteralPath $sourceFile -Value $source -Encoding utf8

@'
// The exact tile-map source only needs these field-carrier interfaces from its parent crate.
#[derive(Clone, Copy)]
pub struct PointI32 { pub x: i32, pub y: i32 }
impl PointI32 { pub fn new(x: i32, y: i32) -> Self { Self { x, y } } }

pub struct BoundingRect { pub left: i32, pub top: i32, pub right: i32, pub bottom: i32 }

#[path = "tile_map.rs"]
mod tile_map;

#[cfg(test)]
mod edge_tests {
    use crate::tile_map::TileMap;
    use std::panic::{catch_unwind, AssertUnwindSafe};

    #[test]
    fn invalid_default_and_explicit_dimensions_fail_like_pinned_rust() {
        for width in 0..10 {
            assert!(catch_unwind(|| TileMap::<i32>::new(width, width)).is_err());
        }
        assert!(catch_unwind(|| TileMap::<i32>::with_tile_size(10, 10, 0)).is_err());
        assert!(catch_unwind(|| TileMap::<i32>::with_tile_size(10, 10, -1)).is_err());

        let mut empty = TileMap::<i32>::with_tile_size(0, 0, 10);
        assert!(catch_unwind(AssertUnwindSafe(|| empty.add_point(crate::PointI32::new(0, 0), 1))).is_err());
        assert!(catch_unwind(AssertUnwindSafe(|| empty.query_rect(&crate::BoundingRect { left: 0, top: 0, right: 0, bottom: 0 }))).is_err());
    }
}
'@ | Set-Content -LiteralPath $wrapperFile -Encoding utf8

rustc --edition=2018 --test $wrapperFile -o $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the pinned tile-map tests' }
& $testExecutable
if ($LASTEXITCODE -ne 0) { throw 'Pinned VisionCortex tile-map tests failed' }
