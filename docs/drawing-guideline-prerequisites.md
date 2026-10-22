# Guideline rendering prerequisites

PushGuidelineSet remains outstanding. Recording a resource while discarding
nonempty guidelines would not complete its rendering behavior.

The pinned WPF native [guideline implementation](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/common/guidelinecollection.cpp)
distinguishes static and dynamic collections. Static coordinates are ordered,
mapped to device space, and associated with rounding offsets. Negative scale
reverses their order. Each geometry point uses the closest guideline's offset on
each axis; equal-distance ties use the lower guideline. This is not a global
translation or uniform scale adjustment. A single guideline on each axis has a
transform-based fast path. Rotation/skew establishes an empty snapping frame;
null and empty collections still consume logical scopes. Dynamic collections
add motion/stabilization state beyond the public static collection path.

Null preserves inherited snapping, whereas a nonnull empty collection establishes
an empty frame. Device-coordinate rounding uses ties toward the greater integer
(`-0.5` rounds to zero); this differs from the lower-guideline choice when two
guidelines are equally close. Nonfinite and sufficiently large float coordinates
have zero rounding offset. These rules follow the pinned native
[rounding helper](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/common/shared/real.h)
and [scope dispatch](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/uce/drawingcontext.cpp).

A portable implementation must determine where each supported primitive applies
snapping: path endpoints/control points, widened strokes, rectangle/image edges,
text and native-surface destinations. Brush sampling and canvas matrix restoration
must remain consistent with the adjusted geometry. Bounds/point hits and resource
queries need separate checks against WPF rather than assuming raster snapping
changes stored geometry. Device rounding ties and nonfinite inputs also require
explicit evidence.

The [native Bezier foundation](native-bezier-path-rendering.md) now preserves
line/cubic/quadratic controls for path and stream drawing/clipping. Arc and other
geometry fallback, widened device-space stroke coverage and original sampling
still require work before guideline rendering can be delivered.

The native [coverage path](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/hw/hwsurfrt.cpp)
widens strokes before snapping their outlines and keeps the original brush or
bitmap sampling transform. Moving a stroked centerline or stretching image texels
to a snapped destination therefore changes behavior. The
[glyph painter](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/WpfGfx/core/glyph/baseglyphpainter.cpp)
adjusts an ordinary glyph run's anchor only on Y; it retains X. A shared canvas
translation cannot reproduce these distinct coverage and sampling rules.

Useful distinguishing tests include multiple guidelines with different offsets,
nearest-guide midpoint ties, negative/non-unit device scale, DPI changes, nested
scopes, rotation/skew no-op behavior, fractional strokes, bitmap sampling, clip
order, mutable collections and query replay. Existing nonempty-guideline backend
rejection remains explicit until this foundation exists; no placeholder method
is added by this investigation.
