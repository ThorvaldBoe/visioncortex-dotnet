# VisionCortex.NET

An independent .NET 10 port of [VisionCortex](https://github.com/visioncortex/visioncortex), with geometry, image, color, path, clustering, and polygon-partitioning primitives.

## Package status

The candidate package is `VisionCortex.NET 0.1.0-preview.1`. It depends on `FloCurves.NET 0.1.0-preview.1`, which NuGet will restore transitively. Both packages are currently available only through the coordinated local feed and have not been published to nuget.org.

Planned package reference:

```xml
<PackageReference Include="VisionCortex.NET" Version="0.1.0-preview.1" />
```

## Quick start: extract a boundary from a binary image

VisionCortex supplies image and geometry primitives. This example creates a one-pixel binary image and traces its boundary:

```csharp
using VisionCortex;

var image = new BinaryImage(3, 3);
image.SetPixel(1, 1, true);

var outline = PathI32.ImageToPath(image, clockwise: true);
Console.WriteLine(outline.ToSvgString(close: true));
```

## Build and API notes

```powershell
dotnet test VisionCortex.sln --configuration Release
```

The current Release suite passes 299 tests on .NET 10. The [public API audit](https://github.com/ThorvaldBoe/visioncortex-dotnet/blob/main/docs/PUBLIC_API_AUDIT.md) maps the ported module surface; the [VTracer surface report](https://github.com/ThorvaldBoe/visioncortex-dotnet/blob/main/docs/VTRACER_SURFACE.md) records consumer-required APIs.

The shared curve-fitting dependency uses `FloCurves.NET`'s 0.8.1 surface. The [harmonization decision](https://github.com/ThorvaldBoe/visioncortex-dotnet/blob/main/docs/FLOW_CURVES_HARMONIZATION.md) documents its behavior and source baseline. License metadata is `MIT OR Apache-2.0`; see [LICENSE](https://github.com/ThorvaldBoe/visioncortex-dotnet/blob/main/LICENSE) and [third-party notices](https://github.com/ThorvaldBoe/visioncortex-dotnet/blob/main/THIRD_PARTY_NOTICES.md).
