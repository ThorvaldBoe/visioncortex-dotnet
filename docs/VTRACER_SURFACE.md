# VisionCortex surface used by VTracer 1.0.0

## Baselines

This inventory compares the local full clones at fixed Git objects. The VisionCortex full clone is clean but currently checked out at a later commit; use the exact release source object via `git archive`, as the reference runner does, rather than assuming the checkout's `HEAD` is the baseline.

| Project | Release evidence | Source object |
|---|---|---|
| VisionCortex | `Cargo.toml` at the source object says `version = "0.9.3"`; this commit is not tagged `0.9.3` | `0062088c89645aac76c00e066deb7e8f53980dd7` |
| VTracer | local tag `1.0.0` | `f045d9e93ad89cbd0339d998a5337d3c8d937a75` |

The VTracer tag's workspace lockfile resolves VisionCortex 0.9.3 and separately resolves `flo_curves 0.3.1` → `roots 0.0.6` for VisionCortex and `flo_curves 0.8.0` → `roots 0.0.8` for VTracer. The local full `flo_curves` clone contains tag `0.3.1` at `7c051879b42c8ac2d7a63cd3214129af42a9fc58`; C# fitting code in `FloCurves031.cs` is translated from that version's `src/bezier/fit.rs` and `src/bezier/basis.rs`. Keep the dependency lines separate: the port does not replace VTracer's direct 0.8.0 fitter with the 0.3.1 behavior.

## Direct API surface and use

Paths and line numbers below refer to the pinned source trees under `C:\Code\rust-library-ports\upstream\`.

| API | VTracer call sites | Behavior VTracer relies on |
|---|---|---|
| `Color`, `ColorImage`, `PointI32`, `PointF64` | `crates/vtracer/src/lib.rs:104-105` re-exports; `config.rs`, `ir.rs`, `frontend.rs`, `frontend/{binary,color_cluster,keying,watershed}.rs`, `colorfit.rs`, `colorfit/*.rs`, `mosaic*.rs`, `optimize.rs`, `svg.rs`, and tests | RGBA storage/default alpha and RGB value equality; row-major images; integer pixel coordinates and f64 path coordinates. |
| `SummedAreaTable::from_color_image`, `get_region_sum_x_y_w_h` | `crates/vtracer/src/frontend/binary.rs:103-128` | Inclusive SAT construction over integer mean RGB intensity; region bounds are clipped by the caller; adaptive-threshold decisions depend on integer division and edge-window area. |
| `BinaryImage` construction, pixel get/set, and `ColorImage::to_binary_image` | `frontend/binary.rs:109-145`, `frontend/watershed.rs`, `ir/region.rs`, `mosaic.rs` tests | Width/height and row-major indexing; safe out-of-range reads return false; threshold predicate is applied once per pixel. |
| `BinaryImage::to_clusters(diagonal)`; `clusters::Cluster::{size,to_binary_image,image_to_compound_path}` | `frontend/binary.rs:142-160`, `fitter.rs:119-133` | Deterministic component scan/order, 4- vs 8-connected adjacency, component bounds and local masks, contour extraction. |
| `color_clusters::{Runner,RunnerConfig,KeyingAction,HIERARCHICAL_MAX,Clusters}` | `frontend/color_cluster.rs:1-4,64-88,96-119` | Pixel visitation and merge order, callback gates, area and thread rejection, hierarchy batching, key-color discard, output ordering, residue color, and solid masks. The blocking and incremental runner paths are expected to agree. |
| `PathI32`, `PathSimplifyMode`, `CompoundPath`, `CompoundPathElement` | `fitter.rs:14-16,81-133`; `mosaic/fit.rs:7,177-203` | Closed contour orientation/order and close semantics; polyline, polygon, and spline simplification; open-path support. |
| `PathSimplify::limit_penalties` | `mosaic/fit.rs:177-180,240-244` | Symmetric staircase reduction with endpoint preservation. |
| `SubdivideSmooth::{find_corners,subdivide_keep_corners,find_splice_points,fit_points_with_beziers}` and `PathI32::smooth` | `mosaic/fit.rs:150-210,240-247`; stacked fitting via `fitter.rs:81-133` | Open/closed handling, forced endpoints, corner/splice indices, subdivision termination, smoothing, and per-slice cubic fit control points. |
| `Spline::from_path_f64`, `Spline::get_control_points` | `mosaic/fit.rs:240-250`, `fitter.rs` spline conversion | Fitted cubic chain ordering and control point representation. |

## Indirect implementation paths to port and compare

1. **Binary segmentation and contour fitting:** `BinaryImage` (`src/image/format.rs`) → `Field`/`BitVec` row-major storage → `BinaryImage::to_clusters` (`src/clusters.rs`) → connected-component walk and `BoundingRect` (`src/bound.rs`) → `Cluster::to_binary_image` → `image_to_compound_path` → shape boundary/rasterizer and path walker → `PathI32`/`CompoundPath` (`src/path/**`) → `PathSimplify`/`SubdivideSmooth`/`Spline` (`src/path/{simplify,smooth,spline}.rs`) → legacy `flo_curves 0.3.1` fit helpers. Component ordering, contour winding/start vertex, nested holes, and all path coordinates are observable in VTracer output.
2. **Hierarchical color frontend:** `Runner::run` or `Runner::start` (`src/color_clusters/runner.rs`) → generic `Builder` / `IncrementalBuilder` (`builder.rs`) → pixel-neighbor collection and merge decisions → `Cluster` color sums, perimeter, neighbors, and `patch_good` deepening/hollow rules (`cluster.rs`, `container.rs`, `builder.rs`) → output order and `to_image_with_hole`. `ColorSum` integer accumulation/averaging (`src/color.rs`) and `BinaryImage` materialization affect layer colors and masks. Full cluster state/output must be compared; cluster count alone is insufficient.
3. **Adaptive binary threshold:** VTracer computes grayscale with integer `(r+g+b)/3`; `SummedAreaTable` (`src/image/sat.rs`) uses the same integer intensity and inclusive bottom-right sums. SAT construction, rectangular queries, caller clipping, auto window selection, and f64 threshold multiplication together determine every output mask bit.
4. **Mosaic segment fitting:** `PathSimplify::limit_penalties` → open corner detection and four-point subdivision → splice detection → `SubdivideSmooth::fit_points_with_beziers`; the ring path additionally calls `PathI32::smooth` then `Spline::from_path_f64`. VTracer's `fit_slice` uses a direct `flo_curves 0.8.0` helper; that boundary is separate from VisionCortex's 0.3.1-backed helpers and should be reported separately in differential results.

## Risk and parity requirements

- Rust `usize` and unchecked indexing/panics have no automatic C# equivalent. Preserve valid-input behavior and explicitly test invalid dimensions, invalid region bounds, empty paths/images, and degenerate polygons where the Rust API has meaningful failure behavior.
- Integer overflow, truncation, alpha handling, and float-to-integer rounding can diverge across runtimes. Compare complete output arrays, cluster membership/order/color sums, contour point lists and cubic control points; separately capture panic/error outcomes for bad inputs.
- Several APIs use Rust closures and type-state builders. The C# shape can differ, but callback invocation order, progress/tick boundaries, and results must match.
- VTracer 1.0.0 contains substantial native frontend and mosaic code in addition to the historic API use. It also re-exports only value types publicly. The direct surface above includes internal crate call sites because those are what the end-to-end consumer compiles against.

## Differential coverage inventory

| Area | Current evidence | Remaining work |
|---|---|---|
| Foundational values/images/SAT/bounds/embedding | C# implementation; tests cover translated VisionCortex examples, full SAT table values, full binary masks, RGBA bytes, floating and integer bound conversion/traversal/grouping, full RGB embedding decode, image rotation/paste, RGBA bilinear interpolation, scalar fields, image callback operations, circular brush strokes, and malformed input behavior | Generate and compare the same outputs from the pinned Rust reference; expand overflow and degenerate cases |
| Binary connected components and basic image operations | C# scanline clustering and bounds/crop/negative; 6 translated tests cover complete pixel membership/order, masks, and 4/8-connectivity | Differential snapshots from Rust; contour extraction and path fitting remain open |
| Color values, conversions, accumulators, and integer helpers | C# `Color`, `ColorI32`, `ColorF64`, `ColorHsv`, and `ColorSum`; 4 tests cover palette/RGBA formatting, HSV, integer average/alpha, merge/subtract, and underflow | Differential snapshots and broader numeric edge coverage |
| Contour/path pipeline | C# circle, ellipse and rounded-rectangle rasterizers; circular arc and full circle spline controls; shape-boundary extraction; `PathWalker`, `SpiralWalker`, closed `PathI32`/`PathF64` reduction, polygon simplification, `CompoundPath`, integer and spline outer/hole contours, Bresenham/triangle rasterization, shape classifiers, corner/splice detection, subdivision, `Spline` chains and SVG; flo fitting follows exact tag `flo_curves 0.3.1` | Expand complete golden control-point outputs for complex/diagonal/hole contours and failure cases; validate against an executable pinned Rust harness when its full local dependencies are available |
| Hierarchical color clustering | C# `Runner`, `RunnerConfig`, builder, incremental runner, cluster/view/materialization APIs; 28/28 synthetic parity cases match the pinned Rust snapshots byte for byte. Each compares output ordering and aggregates plus hashes of the complete cluster-index map and rendered RGBA raster. Separate tests compare blocking/incremental output and callback paths. | Additional malformed-dimension/overflow behavior and C# contour API integration |
| Shape encoding | `ShapeEncoding`, binary and grayscale encoders, hierarchical bit ordering, hex/bit string conversion, decode, weighted diff and partial remainder behavior are ported; 8 tests compare complete 2×2 and 4×4 sequences, hex values, decoding, analog occupancy and scale prefixes with the pinned Rust source expectations | Expand malformed and large-length failure parity; compare exact encoded outputs by executing the pinned Rust tests when the offline dependency blocker clears |
| Polygon partition model and triangulation | C# polygon/props/interface, orientation, vertex type, shared predicates, hole bridge/removal, ear clipping, optimal-DP, monotone partitioning and monotone triangulation are ported; pinned 0.9.3 hexagon and hexagon-with-hole fixtures compare every emitted polygon, triangle and coordinate in order | Expand degenerate fixtures and randomized render equivalence across all three algorithms |
| Remaining VisionCortex modules | Foundational geometry, bounds, image embedding/rotation/paste/bilinear sampling, set operations, color/statistics, clustering, integer and spline contour paths, disjoint sets/grouping, tile map, samplers, morphology/classification, transforms, polar coordinates, shape arcs, four-direction skeletonization, skeleton-weighted significance, `AverageShape` processing and shape encoding are underway | Complete polygon partitioning, exact Rust rotation/skeleton/significance fixtures and broader numeric/sampling edge parity |

The Rust reference harness is `tests/rust-reference`; run it with `pwsh -File tests/rust-reference/run.ps1`. It archives the pinned Git object into the ignored project `target` directory, so it can never accidentally use the newer VisionCortex checkout or write into either upstream repository. The harness itself could not compile in this environment: `bit-vec` is not cached and `index.crates.io` is unreachable. This does not block color-cluster snapshot comparisons because the exact 28 Rust-generated goldens are committed at the pinned VisionCortex source object and the C# tests compare against them. Other modules still need Rust reference outputs.

