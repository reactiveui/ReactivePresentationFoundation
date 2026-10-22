# BitmapCacheBrush detached target layout

The detached-target behavior follows
[WPF v10.0.13 BitmapCacheBrush](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/BitmapCacheBrush.cs).
When `Target` or `AutoLayoutContent` changes, a brush with automatic layout enabled
requests layout for a `UIElement` target without a visual parent or an actual
presentation/native root connection. A non-UIElement visual does not request layout.

The request shares VisualBrush's internal `DetachedVisualLayoutRequest`. It queues
one `DispatcherPriority.Normal` fallback and also participates in ordinary successful
layout completion. The first completion retires both paths before calling user
layout code. Measurement uses infinite width and height, and arrangement uses the
desired size at the origin. Further dispatcher pumps do not repeat the request.

Replacing or clearing the target, or disabling automatic layout, cancels previous
work. Eligibility and request identity are checked again before measurement and
before arrangement, so attachment, native-root connection, target replacement, or
disabling during measurement cannot arrange obsolete content. Reentrant dispatcher
posting hooks cannot republish a canceled request. Dispatcher shutdown or operation
abortion removes both completion paths. Clones retain their visual reference but
schedule independently through normal dependency-property copying; a disabled clone
does not revive a request.

`BitmapCacheBrushLayoutTests` covers deferred one-shot sizing, normal priority,
toggle and replacement cancellation, attachment and presentation connection,
reentrant changes, successful ordinary-layout completion, failed arrangement,
independent cloning, dispatcher shutdown, and operation abortion. The shared helper
also continues to serve the existing VisualBrush layout and native-root tests.

This is managed detached-target layout only. Bitmap allocation, raster cache
invalidation, compositor channels, cyclic rendering, and brush painting remain
backend work. WPF's internal wrapper visual and Visual3D-parent layout alternatives
are not introduced by this change. No public API or presentation-root lifecycle
contract changes.
