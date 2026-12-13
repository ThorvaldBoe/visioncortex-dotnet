# VisionCortex 0.9.3 public API port audit

This audit uses the exact published 0.9.3 source object, `0062088c89645aac76c00e066deb7e8f53980dd7`, from the ignored `target/rust-reference/source-0062088c89645aac76c00e066deb7e8f53980dd7` archive. The upstream working clone is newer, so it is not the authority for this inventory. Rust traits and iterators are represented with idiomatic C# interfaces and enumerables where suitable. Generic `Path<T>`, `Point2<T>`, and `Polar2<T>` are exposed alongside the concrete aliases; a one-to-one spelling match is not required.

## Module mapping

| Rust 0.9.3 modules | C# implementation |
|---|---|
| `bound`, `clusters`, `disjoint_sets`, `tile_map` | `BoundingRect.cs`, `BoundGeometry.cs`, `Clusters.cs`, `DisjointSets.cs`, `TileMap.cs` |
| `color`, `color_stat`, `statistic`, `field`, `point`, `polar` | `Color.cs`, `Statistics.cs`, `Field.cs`, `Point.cs`, `Transform.cs` |
| `image::{format,embedding,sat}`, `sampler` | `Images.cs`, `ImageOperations.cs`, `ImageEmbedding.cs`, `SummedAreaTable.cs`, `Samplers.cs` |
| `numeric::{matrix,perspective}`, `transform` | `Transform.cs` |
| `color_clusters::{builder,cluster,container,runner}` | `ColorClusters/Runner.cs`, `ColorClusters/ColorCluster.cs`, `ColorClusters/Clusters.cs` |
| `path::{compound,paths,reduce,simplify,smooth,spline,util,walker}` | `Paths.cs`, `GenericPath.cs`, `PathReduction.cs`, `PathSimplificationAlgorithms.cs`, `PathSimplify.cs`, `SubdivideSmooth.cs`, `Spline.cs`, `PathGeometry.cs` |
| `shape::{arc,encoding,geometry,morphology,operations,processor,rasterizer,skeleton}` | `ShapeArcs.cs`, `ShapeEncoding.cs`, `Shape.cs`, `ImageOperations.cs`, `AverageShape.cs`, `Rasterizers.cs`, `Skeleton.cs` |
| `polypartition::{hole,polygon,vertex,triangulation,util}` | `PolyPartition/PolygonModel.cs`, `HoleRemoval.cs`, `EarClipping.cs`, `OptimalTriangulation.cs`, `MonotonePartitioning.cs`, `Predicates.cs`, `PublicUtilities.cs` |

The audit checked the baseline's public module tree and public type/function declarations against these implementation areas. Public Rust iteration carriers are returned as `IEnumerable<T>` in C# where that preserves their consumer behavior. Rust's `Point*` aliases have concrete typed counterparts implementing shared interfaces, with the underlying generic path, point, and polar types available as `Path<T>`, `Point2<T>`, and `Polar2<T>`.

## Coverage and remaining work

The implementation spans every public module family in the pinned source, and all 237 C# tests currently pass in Debug and Release. The pinned polygon-utility runner also compiles the baseline utility files and checks their source tests plus wrapper cases. Pinned-source fixtures compare generic path collection, offset, SVG, open/closed, reduction, and invalid-input behavior plus generic integer and floating point/polar operations, including Debug/Release integer overflow and supported SVG formatting; embedding edge fixtures cover seeded-noise images, malformed accessors, and full decode pixels at short and overlength boundaries, full outputs for 256 deterministic finite polygon-predicate cases and seven epsilon, signed-zero, infinity, and NaN cases, plus Debug/Release tile-grid constructor overflow and empty-grid behavior, four seeded disjoint-set runs with 4,096 unions each and full root/group comparisons, 256 seeded ColorI32 arithmetic output/failure cases in both build profiles, full histogram/statistic bits and percentile outcomes before/after sorting for a 16,384-value sample, grayscale sampler sum overflow panic/wrap parity at 4,105² pixels, SAT region-coordinate panic/wrap and unsigned mean behavior at i32-minimum bounds, triangulation outcome/error parity for empty, degenerate, duplicate-point, hole-only and valid polygons, exhaustive 3×3 plus 64 seeded 4×4–9×8 binary-mask cluster/contour output and failure parity under both connectivity modes, shape masks/classification, both boundary traversal orders, and the AverageShape processor tick/reset/result outputs. The polygon outcome fixture found and fixed equal-coordinate monotone sweep ordering: ties follow the pinned Rust comparator reverse input ordering. Earlier predicate comparisons found and fixed a NaN-sign mismatch in `PolygonPredicates.Intersects`: the port now preserves Rust's positive canonical `f64::NAN` sign semantics for the baseline case.

This is an API inventory, not a claim of complete behavioral parity. The remaining milestone is stronger full-output and failure-behavior comparison for less-used public paths, additional numeric and sampling edges, and the library-wide differential suite. See [the VTracer surface report](VTRACER_SURFACE.md) for the detailed downstream call paths and parity inventory, and [the porting plan](../PORTING_PLAN.md) for current milestones.
