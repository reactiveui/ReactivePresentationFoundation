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

A portable implementation must determine where each supported primitive applies
snapping: path endpoints/control points, widened strokes, rectangle/image edges,
text and native-surface destinations. Brush sampling and canvas matrix restoration
must remain consistent with the adjusted geometry. Bounds/point hits and resource
queries need separate checks against WPF rather than assuming raster snapping
changes stored geometry. Device rounding ties and nonfinite inputs also require
explicit evidence.

Useful distinguishing tests include multiple guidelines with different offsets,
nearest-guide midpoint ties, negative/non-unit device scale, DPI changes, nested
scopes, rotation/skew no-op behavior, fractional strokes, bitmap sampling, clip
order, mutable collections and query replay. Existing nonempty-guideline backend
rejection remains explicit until this foundation exists; no placeholder method
is added by this investigation.
