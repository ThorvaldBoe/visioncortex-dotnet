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

The static test-attribute count is 199 (191 under `src/`, 8 under `tests/`), matching the supplied test count. Physical lines include blank lines, comments, documentation, and inline unit tests; this is a transparent file-line inventory, not normalized production/test SLOC. Test attributes were counted statically; the Rust suite was not run.

Use the matching Rust tests as behavioral QA. Translate representative fixtures and invariants for image labels, cluster membership and color sums, bounds, polygon partitioning, and geometry. Compare deterministic outputs and document numeric tolerances. Passing Rust tests alone does not establish C# parity.

## Dependencies and duplicated versions
VisionCortex 0.9.3 depends on flo_curves 0.3.x; the recorded dependency resolution uses 0.3.1 and roots 0.0.6. VTracer 1.0.0 also uses flo_curves 0.8.0 directly, with roots 0.0.8 beneath it. Keep both dependency baselines distinct until API and behavior differences are measured.

## Licensing and attribution
The published 0.9.3 source includes LICENSE-MIT and LICENSE-APACHE; its manifest declares MIT OR Apache-2.0. It also includes Attributions.md. Review the complete files and third-party notices before selecting a target license or carrying over attribution text. This is a factual inventory, not a legal conclusion.

## Proposed C# structure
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

## First-phase non-goals
No C# implementation yet; no image I/O or wrappers; no algorithm redesign; no collapsing flo_curves or roots versions; no license choice before review; no upstream changes.
## QA approach

Use the matching Rust release tests as behavioral reference while porting. Translate test intent and fixtures into C# tests, preserve edge cases, and compare numeric or geometric outputs with explicit, source-informed tolerances. Keep C# tests separate from the Rust suite; passing Rust tests alone does not establish C# parity.


## License readiness proposal

Working profile: MIT OR Apache-2.0, matching the pinned manifest and both complete source license files. Carry forward applicable Attributions.md notices for the modules actually ported in THIRD_PARTY_NOTICES.md. Keep the flo_curves 0.3.1 dependency provenance distinct despite the attribution's v0.8 license link.
Pinned evidence: [manifest](https://github.com/visioncortex/visioncortex/blob/0062088c89645aac76c00e066deb7e8f53980dd7/Cargo.toml), [Attributions.md](https://github.com/visioncortex/visioncortex/blob/0062088c89645aac76c00e066deb7e8f53980dd7/Attributions.md), [MIT text](https://github.com/visioncortex/visioncortex/blob/0062088c89645aac76c00e066deb7e8f53980dd7/LICENSE-MIT), [Apache text](https://github.com/visioncortex/visioncortex/blob/0062088c89645aac76c00e066deb7e8f53980dd7/LICENSE-APACHE). This is a proposal, not a legal conclusion.
