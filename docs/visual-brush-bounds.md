# Visual brush source bounds

The compatibility reference is dotnet/wpf **v10.0.13**:

- [Visual.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Visual.cs): `GetContentBounds`, `CalculateSubgraphBoundsInnerSpace`, and `CalculateSubgraphBoundsOuterSpace`.
- [VisualBrush.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/VisualBrush.cs): `GetContentBounds` requests geometric outer-space bounds, including the brush root's position.
- [UIElement.cs](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs): content bounds come from drawing content, independently of arranged size.

`VisualTreeHelper.GetContentBounds` measures local drawing-command ink. Empty containers and arranged elements with no commands contribute `Rect.Empty`. An element may paint outside its arranged rectangle. Descendant bounds union that content with children after their local clips and offsets; the queried root's own clip and offset are excluded. VisualBrush content bounds include those root properties as well.

The Core helper captures `RenderDrawing` into an ordinary transient DrawingContext and reuses DrawingVisual's command ink computation. It never publishes a temporary DrawingVisual, so measurement does not attach retained brush, geometry, video, or visual observers. The active path covers embedded `DrawVisual` commands as well as children, rejects recursion/depth overflow, and unwinds on exceptions.

Opacity is a playback property and does not remove geometric content. UIElement's existing RenderDrawing visibility behavior still applies; this immediate-mode implementation does not retain a hidden element's previous OnRender commands. Measurement and playback may invoke OnRender separately, so it should produce consistent commands without side effects. Viewport3D keeps its specialized content bounds.

Geometric rectangles can have zero width or height: they are distinct from Rect.Empty. The brush hook and public tree queries preserve geometric unions. Skia uses the same descendant bounds and root properties, then rejects a final zero-area tile as unrasterizable. This avoids a second, divergent subtree calculation. It does not implement all native MIL render-bounds distinctions for individual zero-area commands.

Children already embedded through DrawVisual commands are not unioned again outside their drawing clips. Bounds queries and playback therefore retain the same command placement and clipping for those children.

Clips use conservative geometry bounds, as in the existing retained-ink implementation. Arbitrary visual transforms/effects are outside the current Visual property surface; this change covers available offsets, ClipToBounds, layout clips, drawing clips, and stroked command ink.
