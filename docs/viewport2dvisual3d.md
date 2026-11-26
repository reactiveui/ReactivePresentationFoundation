# Viewport2DVisual3D

`Viewport2DVisual3D` shows a two-dimensional visual on a three-dimensional surface and lets input reach the elements on it.

## Painting

- The visual set in `Visual` is a visual child of the surface: `VisualTreeHelper.GetChildrenCount(surface)` is 1, `VisualTreeHelper.GetParent(visual)` is the surface, and the surface sits in the visual tree of its `Viewport3D`. The visual is not a logical child, as in WPF.
- A framework element on the surface inherits `DataContext` and the other inherited values through the viewport that shows the surface, and loses them when it is removed.
- A hosted element has no layout parent. It is measured with infinite space and arranged at its desired size when it is set, and the layout queue keeps it up to date like any other root.
- `Material` is copied when it is set. The material marked with `Viewport2DVisual3D.IsVisualHostMaterial` (a `DiffuseMaterial`, `SpecularMaterial` or `EmissiveMaterial`, alone or in a `MaterialGroup`) is painted with an image of the hosted visual in place of its brush. The other materials of a group keep their order. A group marked as the host, or more than one host material, throws `ArgumentException`.
- The image spans the outer bounds of the visual; `MeshGeometry3D.TextureCoordinates` (0,0 at the top left, 1,1 at the bottom right) map it onto the mesh, with perspective-correct interpolation and linear filtering.
- The software viewport renderer multiplies the lit response of the layer by the sampled pixel. Transparent pixels leave the pixels behind them and write no depth.
- The image is rendered at one pixel per device independent pixel (at most 2048 pixels on a side) and only when the hosted visual, its layout or the material changed since the last frame; frames in between reuse it. `RenderOptions.CachingHint`, the cache invalidation thresholds and `CacheMode` are stored but do not change this fixed rule.

The image reaches the renderer as `RPF.Presentation.ViewportTextureResource` on `ViewportMaterialLayer.Texture`. These two members are RPF additions in an RPF namespace, needed because the renderer assembly sees only public types of `RPF.PresentationCore`. A host must register an `IVisualRasterizer` in `ImageServices.VisualRasterizer`, as the Skia host does; without one the host material draws nothing.

## Input

- A ray hit on the surface maps through the texture coordinates of the hit triangle to a point of the hosted visual (`Viewport2DVisual3D.GetIntersectionInfo` of WPF). `UIElement.InputHitTest` continues the hit test inside the hosted visual at that point, so the element under the pointer is the target. A transparent area falls back to the viewport control.
- `Mouse.GetPosition`, `MouseEventArgs.GetPosition`, `TranslatePoint`, `PointToScreen` and `PointFromScreen` convert between the window and a hosted element through the projection of the surface (and back through a ray). `TransformToAncestor`, `TransformToDescendant` and `TransformToVisual` return a general transform that crosses the surface; `Visual.TransformToAncestor(Visual3D)` returns a `GeneralTransform2DTo3D` that ends in the coordinates of the 3D ancestor.
- Routed events raised on a hosted element tunnel and bubble through the surface to the viewport control and its ancestors; mouse over state, mouse enter and leave, mouse capture and keyboard focus follow the same chain (covered by `Viewport2DVisual3DTests`). `IsVisible` of a hosted element is computed from the viewport control that shows the surface; this part has no test, because it needs a presentation source.

## Not covered

- The window-level pointer dispatch of `RPF.Platform` (`WindowInputDispatcher`) walks the two-dimensional tree itself and does not look into surfaces, so pointer input from a real window does not yet reach hosted elements; the paths above work through `UIElement.InputHitTest` and the mouse device.
- Keyboard focus and tab navigation do not move between a hosted tree and its window, and `IsEnabled` of the viewport control is not inherited by hosted elements.
- The hosted tree has no presentation source, so `Loaded`, `Unloaded` and `PresentationSource.FromVisual` do not apply to it.
- Touch and stylus resolve their targets with the same input hit test and chains, but no test covers them over a surface.
- Changes to a sub-property of the material (a brush color, for example) do not regenerate the copy of the material; set the material again.
- The hosted visual is drawn at its own origin; content whose outer bounds start away from the origin is clipped.

Verified on Linux. Not verified on Windows or macOS.
