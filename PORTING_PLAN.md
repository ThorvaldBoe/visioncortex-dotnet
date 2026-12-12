# VisionCortex C# Porting Plan

Upstream: [visioncortex/visioncortex](https://github.com/visioncortex/visioncortex)  
Baseline: crate release 0.9.3, source commit 0062088c89645aac76c00e066deb7e8f53980dd7. No 0.9.3 Git tag exists remotely; this SHA comes from the published crate .cargo_vcs_info.json.

## Responsibilities and modules
VisionCortex provides computer-vision and graphics primitives: bounds, binary and color clustering, image and color statistics, fields, paths, points, polar/numeric helpers, sampling, shapes, transforms, disjoint sets, polygon partitioning, and tile maps. Top-level modules include bound, clusters, color_clusters, disjoint_sets, polypartition, and tile_map, with supporting geometry and image modules.

## Initial source scope
Original supplied snapshot (counting method unspecified): 6,983 production LOC, 4,277 test LOC, 199 tests.

Rechecked Rust source inventory at the pinned commit using raw physical line counts:

| Source area | Rust files | Physical lines |
|---|---:|---:|
| `src/` | 57 | 12,933 |
| `tests/` | 3 | 1,055 |

The static test-attribute count is 199 (191 under `src/`, 8 under `tests/`), matching the supplied test count. Physical lines include blank lines, comments, documentation, and inline unit tests; this is a transparent file-line inventory, not normalized production/test SLOC. The archived exact source suite has since run offline: 191 unit tests, 8 integration tests, and 2 doctests pass.

Use the matching Rust tests as behavioral QA. Translate representative fixtures and invariants for image labels, cluster membership and color sums, bounds, polygon partitioning, and geometry. Compare deterministic outputs and document numeric tolerances. Passing Rust tests alone does not establish C# parity.

## Dependencies and duplicated versions
VisionCortex 0.9.3 depends on flo_curves 0.3.1 and roots 0.0.6. VTracer 1.0.0 also uses flo_curves 0.8.0 directly, with roots 0.0.8 beneath it. Preserve these version-specific implementations and behavior in the port; do not harmonize them unless API and behavioral compatibility is established with evidence.

## Licensing and attribution
The target applies MIT OR Apache-2.0, matching the pinned 0.9.3 manifest and both complete upstream license texts. THIRD_PARTY_NOTICES.md carries the pinned Attributions.md notices and source-module map for the eight identified components, including the flo_curves 0.3.1 versus v0.8 attribution link mismatch.

## C# structure
- src/VisionCortex/: geometry, image, clustering, partitioning, and tile-map namespaces.
- tests/VisionCortex.Tests/: baseline fixtures, algorithm invariants, and parity checks.
- docs/: module map, attribution inventory, and compatibility decisions.
- VisionCortex.sln: library and test projects.

## Milestones
1. Reproduce source from the recorded commit and inventory public types, tests, and attribution.
2. Map Rust generics, traits, and numeric/image representations to a reviewed C# API.
3. Port foundational data structures and geometry with direct parity tests.
4. Port clustering, polygon partitioning, and tile maps.
5. Compare translated test behavior against Rust expectations and record intentional differences.

## Current status
The source report is in [docs/VTRACER_SURFACE.md](docs/VTRACER_SURFACE.md). Baselines are VisionCortex 0.9.3 at commit `0062088c89645aac76c00e066deb7e8f53980dd7` (the release commit has no `0.9.3` Git tag) and VTracer tag `1.0.0` at `f045d9e93ad89cbd0339d998a5337d3c8d937a75`. C# implementations now span the baseline's public module groups; full parity remains in progress. Neither upstream checkout is modified.

| Milestone | Status |
|---|---|
| Repository and baseline inventory | Complete; clean target checkout and both upstream baselines verified |
| VTracer surface and dependency-path report | Complete initial inventory; see `docs/VTRACER_SURFACE.md` |
| Foundational C# library and translated regressions | In progress: point aliases and operations across f32/f64/i32/u8/usize, colors/accumulators/statistics, `Field<T>` (including mutable span access), generic scalar/mono fields, binary/color images with rotate, paste, bilinear sampling with Rust float-cast edge behavior, byte-level BitVec operations and padding semantics, callback operation, circular stroke and skeleton-weighted significance, summed-area table, integer/floating bounds (including pairwise geometry, aggregate grouping, failure cases, and Rust-compatible saturating float casts), image embedding, scanline components, disjoint sets/grouping with opaque labels, recursive cluster bridge splitting, tile map, binary/grayscale samplers (including empty dimensions and out-of-range failure behavior), rectangular/perspective transforms and matrices (including pivot, singular, 1×1, and empty inverse cases), polar coordinates, hierarchical shape encoding/decoding/diff, shape arc/rasterizer/classification/morphology (including the full pinned 32×32 morphology golden, empty dimensions, excessive depth, and all three triangle scan-conversion and rasterization fixtures), skeleton and `AverageShape` processor, polygon/vertex and exported sweep utility models, shared predicates, hole removal and all three polygon triangulators, boundaries, path/spiral walking/reduction/smoothing/simplification/intersection including public raw radial-distance, Douglas–Peucker, and combined point-list reducers, flo_curves 0.3.1 fitting, splines, and integer/spline compound contours with enclosed holes; spline SVG uses the shared Rust-compatible numeric formatter with ties-to-even precision-zero behavior; direct path-walker and polygon-mode image-path outputs pin straight-run endpoint reduction, winding, simplification, concavity, and a hole; cluster compound contours now compare complete None/Polygon paths and bit-exact outer/hole spline controls at a nonzero source offset; open corner/splice flags and every inserted subdivision point compare by exact floating-point bits; raw path-reducer outputs now compare complete integer coordinates and floating coordinate bit patterns for each exported algorithm; pinned fit controls and three spline-from-image scenes compare every control-point bit; skeleton masks, full statistics, significance, counts and boundaries now have pinned complete-output comparisons; integer and floating closed-path reduction cases compare complete coordinates (floating values by exact bit pattern), tolerance edges, and panic-equivalent failure results; all six recursive `Cluster::break_cluster` cases now compare complete points, bounds, masks, and split ordering with Rust; shape encodings now compare complete layer sequences, encoded bits/hex strings, decoded masks, weighted diffs, upscale-prefix behavior, malformed parser failures, and every encoded bit plus decoded pixel at the maximum supported length against the pinned source; complete embedding and decoded-pixel byte outputs are now compared for patterned and sparse 128×128 images; binary and grayscale sampler parity now compares resampled masks, bounds, every individual pixel's occupancy, and whole/subregion samples on square, nonsquare, cropped, and padded scenes; summed-area-table parity compares the complete integral table, all valid rectangular subregion sums and means by exact bits, boundary queries, and invalid region failures; bounds parity compares all selected rectangle, pairwise, floating, aggregate, and failure outputs against a pinned Rust oracle; packed image difference counting compares full BitVec bytes including padding against the exact baseline; color/binary conversion compares RGBA bytes, complete masks, packed output and predicate order with the exact baseline; ColorSum and ColorI32 arithmetic now wrap in Release and throw on overflow in Debug like the pinned Rust builds; seeded TileMap point and perimeter query results now compare against the exact pinned source; randomized polygon tests reproduce the Rust seed for 200 cross-algorithm render comparisons and 1,000 arbitrary-input no-throw cases; 196 .NET tests pass |
| Exact Rust differential fixtures for the VTracer-used surface | `run.ps1` runs the exact archived VisionCortex 0.9.3 Cargo suite offline: 191 unit tests, 8 integration tests (including all 28 color-cluster snapshots and randomized polygon render equivalence), and 2 doctests pass; it then runs the version-pinned 0.3.1 dependency harness. The Windows runner normalizes CRLF in ignored archive snapshot copies only. All 37 standalone source runners pass; `run-color-overflow-release.ps1` compares packed accumulator and signed color arithmetic overflow results against optimized pinned Rust; `run-image-operation-padding.ps1` compares `BinaryImage::diff_and_count` and packed result bytes for odd-sized images against pinned VisionCortex, including inverted final-byte padding; `run-image-format-full-output.ps1` compares RGBA bytes, conversion masks and callback visitation order; `run-compound-contours.ps1` pins both contour path modes and bit-exact outer/hole spline control chains after cluster offsetting; `run-tile-map-full-output.ps1` compares all point buckets and canonicalized perimeter bucket contents for 20 seeded rectangles and 30 points; `run-smooth-open-output.ps1` compares open-corner and splice flags plus full subdivision point bits; `run-shape-encoding-failures.ps1` compares parser return/panic behavior for empty, odd-length, invalid-digit, unsupported-length, and immediately-over-maximum strings; `run-shape-encoding-maximum.ps1` compares all 109,225 encoded bits and all 65,536 decoded pixels at the maximum supported encoding length. `run-path-walker.ps1` asserts complete clockwise/counterclockwise rectangle and concave paths, both ring contours, and full polygon-mode image paths after applying the pinned simplifiers. `run-path-reduce.ps1` and `run-path-f64-reduce.ps1` compare complete integer/floating closed-path reduction outputs and empty/open failure outcomes; `run-path-reduction-algorithms.ps1` compares the full output sequences of the publicly exported radial-distance, Douglas–Peucker, and combined point-list reducers; `run-break-cluster.ps1` compares every pinned bridge-splitting case; `run-shape-encoding.ps1` compares complete pinned encoding/decode/diff outputs; `run-image-embedding-full.ps1` compares all embedding bytes and decoded RGB pixels for patterned and sparse full-size images; `run-sampler-full-output.ps1` compares complete masks, bounds, and per-cell/region occupancy results; `run-sat-full-output.ps1` compares all valid subregion sums/means and the entire table; `run-bounds-full-output.ps1` compares pairwise rectangle relations, traversal, floating bounds, aggregates, and failure/cast edges. `run-flo031-controls.ps1` and `run-spline-images.ps1` compare full spline control-point bit patterns with the exact VisionCortex/flo_curves baseline; `run-skeleton-significance.ps1` supplies the exact skeleton/statistics/significance oracle. Remaining parity work is in .NET output/failure comparisons, not Rust baseline availability. |
| Remaining VisionCortex 0.9.3 modules and tests | In progress: implementations span the baseline public modules, with 196 .NET tests passing; the exact-seed randomized polygon render test and 1,000 arbitrary-input no-throw cases are included. Broader exact numeric/sampling edge parity, full outputs and failure comparisons across less-used APIs, and library-wide cross-runtime differential coverage remain |

The initial slice is not a complete library port or a claim of full parity. Each completed module group should add full-output fixtures and edge/failure coverage before the next broad slice.

## First-phase boundaries
Before the first combined VTracer build: no image I/O or wrappers, no algorithm redesign, and no dependency-version harmonization. The later harmonization phase is tracked in ../vtracer-dotnet/PORTING_PLAN.md. Review source provenance and notices before any license changes; do not modify upstream repositories.
## QA approach

Use the matching Rust release tests as behavioral reference while porting. Translate test intent and fixtures into C# tests, preserve edge cases, and compare numeric or geometric outputs with explicit, source-informed tolerances. Keep C# tests separate from the Rust suite; passing Rust tests alone does not establish C# parity.


## License and notice files applied

Applied profile: MIT OR Apache-2.0. The repository contains LICENSE and THIRD_PARTY_NOTICES.md, plus LICENSE-MIT and LICENSE-APACHE. The notice file records the pinned source evidence and third-party material carried forward.
