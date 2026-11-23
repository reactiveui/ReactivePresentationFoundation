# Managed geometry compatibility

RPF implements the WPF-shaped two-dimensional geometry family in `PresentationCore`: `Geometry`, `LineGeometry`, `RectangleGeometry`, `EllipseGeometry`, `PathGeometry`, `StreamGeometry`, `GeometryGroup`, `CombinedGeometry`, figures and segment collections. This work continues SDK/backend-settings-only source migration; application namespaces remain `System.Windows.Media`.

The managed C# implementation supports dependency properties, graph cloning and freezing, transforms, path markup (`F M L H V C S Q T A Z`, including relative coordinates), adaptive Bézier/elliptical-arc flattening, fill containment, polygon area and Boolean operations. Polygon clipping and offsetting use the pure C# Clipper2 package. Geometry calculation requires no Windows native geometry library. The existing Rust window/platform backends remain responsible for OS services on Linux and macOS; this geometry section does not add an unnecessary native geometry dependency.

`Pen`, `DashStyle`, and `DashStyles` expose the WPF stroke configuration and Freezable lifecycle. Radius properties follow the WPF dependency-property contract, including storage of negative/nonfinite values. `EllipseGeometry(Rect.Empty)` throws `ArgumentException`, matching WPF. Primitive area calculations use analytic formulas and affine determinants.

`PathGeometry` keeps WPF's nullable-oblivious reference metadata on its figure-taking constructors, `Figures` property and `AddGeometry` parameter. This preserves the source and reflection contract of the .NET 10.0.13 WPF reference surface while retaining the implementation's explicit argument checks.

The portable Skia renderer accepts line, path, stream, group and Boolean geometries and transformed primitive contours. Fill rules, unfilled figures and unstroked segments are retained. Geometry bounds and calculations use adaptive line approximation for general paths; this is not a bit-for-bit reproduction of WPF's native curve processing. Flattening tolerance, extreme/nonfinite coordinates, stroke cap/join/dash details, exact serialization metadata and package consumption require explicit validation before making an application-level parity claim.

Path appending and group conversion now retain curve segments and WPF's identity
figure sharing. Transformed arcs use the source-derived native float calculation
in C#. See [figure assembly](geometry-figure-assembly.md) for transform ordering,
primitive packaging, validation, and the native zero-radius output limitation.
See [stream geometry compatibility](stream-geometry-compatibility.md) for command
coalescing, writer publication and retained resource invalidation.

## Migration and binary libraries

Follow [the consumer SDK guide](consumer/getting-started.md). Keep application XAML, C# namespaces and project references, and select the RPF SDK/package set and portable backend in every relevant project. The existing SDK recognizes WPF-shaped project settings; this work does not require an application-side geometry adapter.

Unchanged prebuilt WPF libraries can be loaded through `RPF.Wpf.Compatibility` and the SDK-generated portable launcher when their referenced APIs and compiled markup are implemented. See [architecture and compatibility](architecture-and-compatibility.md) and [the compatibility package](../src/RPF.Wpf.Compatibility/README.md). Absence of COM/ActiveX alone is insufficient: a library can still depend on unsupported APIs, BAML, Windows native imports or other platform services. Rebuilding available library source against the RPF SDK remains the easiest way to expose unsupported dependencies during compilation.

## Scope and validation

The repository's [parity inventory](api-parity-worklist.md) remains the authority for recorded reference-signature coverage. Adding geometry types does not establish complete WPF parity or certify every WPF application. Linux checks for this section are recorded below after integration. macOS and Windows execution require those operating systems and are not inferred from Linux results.

Sources used for the API contract include the repository's WPF reference snapshot and the [official WPF geometry implementation](https://github.com/dotnet/wpf/tree/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media). Polygon operations use [Clipper2's managed library](https://github.com/AngusJohnson/Clipper2/tree/main/CSharp).

Final Linux validation for this section: strict integrated net10.0 presentation and portable Skia test builds passed with zero warnings/errors, and 74 focused tests passed. The [validation receipt](validation/geometry-2026-10-21/README.md) records the commands, assembly hashes and bounded metadata audit: 21 matching class/interface shapes, zero missing accessible declarations and zero method-contract mismatches in that cohort. The whole-product parity inventory is not recomputed by this receipt.

## Strokes

`GetWidenedPathGeometry`, `StrokeContains`, `GetRenderBounds(pen)` and the hit testing of stroked shapes follow the caps, joins, miter limit and dashes of the pen, and the Skia renderer draws the same; see [small-parity-fixes.md](small-parity-fixes.md).

Verified on Linux. Not verified on Windows or macOS.
