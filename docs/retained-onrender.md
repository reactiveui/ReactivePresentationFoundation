# Retained element rendering

`UIElement` records only its protected `OnRender` callback. The first visible drawing or bounds request after local render invalidation records a complete command array; subsequent playback and bounds requests reuse that array. Public `RenderDrawing` overrides continue running immediately on every call.

Explicit `InvalidateVisual`, render property metadata, layout invalidations and render-size changes dirty local content. Presentation invalidation still bubbles to ancestors, but that notification alone does not dirty their command streams. An invalidation during recording keeps the completed command stream useful for the current request and leaves the element dirty for another recording on the next request. Recursive playback uses the previous complete snapshot until the active callback completes. Failed callbacks leave the prior snapshot intact and the element dirty for retry.

Hidden and collapsed elements do not invoke `OnRender`. Geometric bounds queries can read their last completed snapshot; ordinary painting omits it. Pending invalidations rebuild when the element is visible again. An element hidden before its first recording has no retained ink.

Commands retain live resource identities, including mutable brushes and geometry. Bounds are measured from the current resource state on every query. This cache introduces no resource subscriptions; resource changes do not themselves rerun `OnRender`. Existing resource and property invalidation paths remain responsible for scheduling presentation.
