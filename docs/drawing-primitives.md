# Line and ellipse drawing commands

DrawingContext now accepts the static and animated WPF DrawLine and DrawEllipse
overloads, including the canonical parameter names/order and oblivious reference
annotations. The eight-parameter ellipse overload has one narrow parameter-count
suppression because grouping arguments would change the WPF signature.

Commands use real LineGeometry/EllipseGeometry and retain the supplied paint
resources. No-paint calls skip geometry and clock work; closed contexts reject
calls before the no-paint check. Unanimated generated geometry is frozen, avoiding
retained geometry-change subscriptions and animation-state allocation. Animated
geometry uses the existing typed clock application and weak subscription path.
Stopping clocks restores base values and updates subsequent paints without a new
recording. RPF currently rejects incompatible clock types while recording; exact
native RenderData validation timing is not certified.

Drawing-tree queries copy value-based primitive geometry and reattach its clocks.
Unanimated copies are frozen; animated copies preserve live clocks. This keeps
query-generated geometry separate from the retained recording. Explicit
DrawGeometry resources retain their existing identity semantics. Negative ellipse
radii use the existing absolute-radius geometry bounds and raster behavior.

The implementation follows the supported path of
[WPF v10.0.13 DrawingDrawingContext](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingDrawingContext.cs).
Skia playback uses the established geometry pipeline for fill, stroke, clipping and
transforms. Bounds/hit-test and native device precision retain that pipeline's
documented limits.

The [DrawingContext facade](drawing-context-facade.md) now exposes these operations
as abstract slots on a DispatcherObject-based contract, with recording implemented
by RPF.Presentation.DrawingRecorder. Glyph/font prerequisites and remaining drawing
operations are tracked separately; these additions do not establish complete API parity.
