# Drawing state scope validation — 22 October 2026

PushTransform and both PushOpacity overloads now retain real scoped state across
recording, drawing-tree conversion, ink/point hits, weak resource observations and
Skia playback. Null/identity scopes pair correctly, Pop rejects underflow, and
closure balances open scopes before transient playback. Recorder depth tracking
avoids allocating another stack; opacity one avoids a composition layer.
See [behavior and limits](../../drawing-state-scopes.md).

All 190 selected Linux net10.0 tests pass: 64 managed presentation cases, 122 Skia
playback cases and four mixed media transaction cases. Builds pass with zero
warnings/errors. Per-class counts and raw logs accompany this receipt.

New cases cover abstract declarations, unchanged ordinary callers, null/identity
scopes, automatic closing, thread/closed ordering, invalid opacity clock atomicity,
transform and clip order, live resource identity/retirement, rotated/sheared shape
hits, scaled strokes, singular exclusion, group recording, clock stop/base values,
overlap/nested composition, special opacity clamping and canvas restoration after
unsupported content throws. Existing drawing, brush, cache, image, native-frame
viewport/video lifetime and retained-render regressions also pass. Half opacity
uses an 8-bit alpha of 128 and expected white contribution 127, with the existing
one-channel raster tolerance.

[The raw metadata report](declared-surface.json) has four missing DrawingContext
operations and zero extra declared rows. The same embedded ordinary source caller
compiles against both Microsoft.WindowsDesktop.App.Ref 10.0.13 and RPF. Build the
adjacent C# auditor in an isolated temporary directory outside product build
imports; its four arguments are the framework reference directory, candidate path
list, WPF reference path list and type-name list. Scope includes declared accessible
symbols, hierarchy, flags, parameter names/defaults and explicit interfaces; most
attributes, recursive annotations, physical assembly identity and native runtime
equivalence remain excluded. Frozen inventory totals are unchanged.

Bounds remain conservative for rotated curves/complex clip intersections and
composite Drawing resource hits retain enclosing-bounds behavior. Hardware GPU,
native Windows/macOS behavior and complete WPF API/geometry equivalence are not
certified by this managed/Linux CPU raster gate.

WPF references: [drawing recorder](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingDrawingContext.cs),
[native opacity policy](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/common/shared/utils.h),
and [native composition](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/uce/drawingcontext.cpp).
