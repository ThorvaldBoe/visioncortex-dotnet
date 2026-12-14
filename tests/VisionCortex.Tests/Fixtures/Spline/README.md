# Spline fitting fixtures

The current VisionCortex .NET fitter uses flo_curves 0.8.1. Its deterministic .NET regression goldens are:

- `flo081-controls-dotnet.snap`
- `image-splines-flo081-dotnet.snap`
- `smooth-full-output-flo081-dotnet.snap`

These capture the migrated fit controls, complete image-to-spline output, and smoothing output that includes the new fitter. Independent endpoint, validity, and chain-continuity assertions remain in `SplineTests.cs`.

The existing `flo031-controls.snap`, `image-splines.snap`, and `smooth-full-output.snap` fixtures are historical pinned-source evidence for the original VisionCortex 0.9.3 / flo_curves 0.3.1 behavior. The `run-flo031-controls.ps1`, `run-spline-images.ps1`, and `run-smooth-full-output.ps1` runners continue to reproduce that historical source behavior. Do not interpret those outputs as expected results for the harmonized .NET 0.8.1 fitter.
