# Flow Curves harmonization decision

## Common target

Use the published `flo_curves 0.8.1` release as the common .NET dependency for VisionCortex and VTracer. The upstream fitter source is [`src/bezier/fit.rs` at 0.8.1](https://github.com/Logicalshift/flo_curves/blob/0.8.1/src/bezier/fit.rs); its package metadata identifies the project and declares `Apache-2.0` ([published crate metadata](https://docs.rs/crate/flo_curves/0.8.1/source/Cargo.toml.orig)). The matching license is included with the source release and the project distribution notices.

Do not use the local upstream checkout's untagged `0.8.2` development state as the target baseline.

## Why 0.8.1

VisionCortex uses cubic fitting at two call sites in `SubdivideSmooth`: fitting a densified path and fitting a point sequence directly. VTracer uses the same cubic-fit surface. Both only need the regular fit API; VisionCortex does not use the new predicted-parameter entry point.

Compared with published 0.8.0, the 0.8.1 fitter has a contained but observable behavior change: after the initial refit it performs up to seven more reparameterization passes, stopping when the error improvement ratio exceeds `0.95` or the tolerance is met; it clamps each Newton-refined parameter to `[0, 1]`; and it offers a separate cubic-fit overload that accepts predicted `t` values. The shared consumers use the regular fit entry point, so predicted-`t` support is not required for this migration. More iteration and bounded parameter refinement can change control points, subdivision locations, and downstream SVG path geometry on some inputs. This is an algorithm and output migration, not a namespace-only update.

The change is manageable because it is localized to the fitter and the current consumer surface only calls regular curve fitting. Both applications already depend on this fitter surface. Converging on 0.8.1 avoids carrying two .NET algorithms and makes its release-specific output behavior common to both consumers.

## Source and baseline provenance

The Rust source baselines remain distinct: VisionCortex 0.9.3 resolved `flo_curves 0.3.1`; VTracer 1.0.0 resolved `flo_curves 0.8.0`. These are retained as historical attribution and source-comparison evidence. The shared .NET target is published `flo_curves 0.8.1`, using `src/bezier/fit.rs` and the release's Apache-2.0 license. No upstream Rust checkout is modified, and no behavior is attributed to the untagged 0.8.2 development state.

VisionCortex's prior 0.3.1 fit-control fixtures and recorded Rust parity results document the original pinned source behavior. They are not expected output claims for the harmonized 0.8.1 implementation. The broader VisionCortex parity effort remains paused; only this consumer-required fit migration is in scope.

## Consumer integration

`SubdivideSmooth.FitPointsWithBeziers` and `SubdivideSmooth.FitPointsWithBezier` delegate to `FloCurves.V0_8_1.Bezier.CurveFitting` and translate between VisionCortex `PointF64` values and `Coord2`. The private `FloCurves031` translation was removed after both call sites migrated. VisionCortex consumes `FloCurves.NET 0.1.0-preview.1` through a `PackageReference`; VTracer consumes the same package and fitter surface. The coordinated packages remain unpublished preview artifacts.
