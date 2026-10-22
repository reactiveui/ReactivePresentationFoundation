# Remaining drawing state operations

PushTransform and both PushOpacity overloads are now delivered through coordinated
recording, conversion, bounds, point-hit and playback changes; see
[drawing state scopes](drawing-state-scopes.md). The original clip-only ink stack
has been replaced with matrix/clip snapshots for mixed scopes. Opacity masks now
preserve this shared stack discipline. Remaining guideline operations must do so
as well. Legacy
effect scopes are now delivered; see [legacy effect scopes](legacy-effect-scopes.md).

The implementation uses shared scope bookkeeping, retains Transform
identity and opacity clocks, rejects Pop underflow and automatically balances open
scopes when closing. Null/identity transforms and opacity one still establish a
logical scope. Drawing-tree queries must produce nested DrawingGroups preserving
the resources and clocks.

Transform bounds and point hits require cumulative matrices and clips captured in
the coordinate system active when pushed. Inverse matrix tests must preserve
shape/stroke semantics and explicitly handle singular transforms. Mutable or
animated transforms must refresh retained ink through the weak resource observer
path. Existing composite Drawing resource hits still have separate enclosing-bounds
limitations.

Opacity needs a group layer so overlapping children receive opacity once after
composition. Multiplying every leaf's alpha produces different pixels. A save-only
fast path can avoid a layer for opacity one while preserving stack pairing.
Clock observation must share identity deduplication and rollback/retirement with
existing image/video clocks. Rendering exceptions must restore canvas state.

Required tests include mixed clip/transform/opacity nesting, coordinate order,
rotated/sheared shape and stroke hits, singular matrices, live transforms,
overlapping translucent children, clock stop/hold, query identity, foreign-thread
and closed-state ordering, underflow, auto-pop and publication rollback. Opacity
mask is now delivered in [drawing opacity masks](drawing-opacity-masks.md).
Guidelines remain separate work.

References: [WPF v10.0.13 generated recorder](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/RenderDataDrawingContext.cs),
[recording closure](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/RenderDataDrawingContext.cs),
and [drawing tree recorder](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingDrawingContext.cs).
