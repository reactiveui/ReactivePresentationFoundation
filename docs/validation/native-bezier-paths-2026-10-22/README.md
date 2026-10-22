# Native Bezier path validation — 22 October 2026

Path and stream rendering/clipping preserve native cubic and quadratic controls,
including poly variants. Geometry transforms are sampled once per built path and
applied to endpoints and controls. Null figure/segment collections remain empty.
Arc-containing paths and other geometry families retain whole-path flattening.
See [behavior and limitations](../../native-bezier-path-rendering.md).

All 148 selected Linux net10.0 Skia tests pass with no failures/skips. Eleven new
cases cover transformed cubic/quadratic path/stream fills, curve clips, null
collections, a mixed-arc fallback, poly-curves, unfilled figures and unstroked gaps.
Curve cases compare every pixel with independently constructed native SKPathBuilder
references; the arc case compares explicit flattening. Existing state, masks,
legacy effects, drawing/image/brush/cache, viewport/video and ink tests also pass.
The final product/test build has zero warnings/errors. Per-class logs and counts
accompany this receipt.

The [declared symbol report](declared-surface.json) is byte-identical to the
previous opacity-mask report: two missing DrawingContext operations and zero extra
rows, with the same ordinary caller compiling against both reference sets.
Regenerate with the [previous C# auditor](../drawing-opacity-masks-2026-10-22/SourceAudit.cs).
This section changes private renderer implementation, adding no canonical API
slots. That scoped declaration check excludes most attributes, recursive
annotations, physical assembly identity and native runtime equivalence.

## Fixed-input performance sample

The adjacent C# benchmark renders eight open cubic contours on a 64-square CPU
surface: 50 warm-up frames followed by 500 measured frames. Inputs, runner and
dependencies are identical; only RPF.Wpf.Skia.dll differs between the captured
before/after directories. The baseline is the build from local commit 2175b5a3.
Assembly hashes and raw JSON receipts accompany the sources. The reflection flag
in each receipt confirms which path implementation was loaded.

Copy Benchmark.cs and Benchmark.csproj to an isolated temporary directory outside
repository imports. Build against a net10.0 test output directory using
`dotnet build -c Release -p:RendererDirectory=/absolute/output -o /temporary/runner`.
Run the same emitted CurveBenchmark files alongside each build's DLL dependencies
and Linux-x64 libSkiaSharp.so. Keep product configuration and .NET version fixed.
The project references the chosen output directory; it does not build product code.

Captured managed allocation falls from 399,612,088 to 198,216,088 bytes over 500
frames (799,224 to 396,432 bytes/frame, about 50% less). Single elapsed samples are
1.96 s before and 1.17 s after. Managed current-thread allocation excludes native
allocation; timings are illustrative single samples, not broad performance claims.
Raster coverage intentionally changes from subdivision to native curves, so the
sample is a feature comparison rather than an identical-output benchmark. It is
not a native WPF performance comparison.

Full WPF parity remains incomplete. Core bounds/hits retain their existing
algorithms; arc fidelity and full pen/join behavior are separate work. Guideline
snapping still needs widened device-space outlines and unchanged texture/brush
sampling. Native Windows/macOS and hardware GPU behavior are not certified by
these Linux CPU tests. Frozen inventory totals remain unchanged.
