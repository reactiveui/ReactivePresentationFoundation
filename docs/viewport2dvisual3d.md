# Viewport2DVisual3D

`Viewport2DVisual3D` shows a two-dimensional visual on a three-dimensional surface and lets input reach the elements on it.

## Painting

- The visual set in `Visual` is a visual child of the surface: `VisualTreeHelper.GetChildrenCount(surface)` is 1, `VisualTreeHelper.GetParent(visual)` is the surface, and the surface sits in the visual tree of its `Viewport3D`. The visual is not a logical child, as in WPF.
- A framework element on the surface inherits `DataContext` and the other inherited values through the viewport that shows the surface, and loses them when it is removed.
- A hosted element has no layout parent. It is measured with infinite space and arranged at its desired size when it is set, and the layout queue keeps it up to date like any other root.
- `Material` is copied when it is set. The material marked with `Viewport2DVisual3D.IsVisualHostMaterial` (a `DiffuseMaterial`, `SpecularMaterial` or `EmissiveMaterial`, alone or in a `MaterialGroup`) is painted with an image of the hosted visual in place of its brush. The other materials of a group keep their order. A group marked as the host, or more than one host material, throws `ArgumentException`.
- The image spans the outer bounds of the visual; `MeshGeometry3D.TextureCoordinates` (0,0 at the top left, 1,1 at the bottom right) map it onto the mesh, with perspective-correct interpolation and linear filtering.
- The software viewport renderer multiplies the lit response of the layer by the sampled pixel. Transparent pixels leave the pixels behind them and write no depth.
- The image is rendered at one pixel per device independent pixel (at most 2048 pixels on a side) and only when the hosted visual, its layout or the material changed since the last frame; frames in between reuse it. The caching options do not change this fixed rule: they are carried as WPF carries them, see "Caching options".
- A change of a property of the material that was set (`AmbientColor`, for example; covered by a test) makes the surface copy and prepare the material again.

The image reaches the renderer as `RPF.Presentation.ViewportTextureResource` on `ViewportMaterialLayer.Texture`. These two members are RPF additions in an RPF namespace, needed because the renderer assembly sees only public types of `RPF.PresentationCore`. A host must register an `IVisualRasterizer` in `ImageServices.VisualRasterizer`, as the Skia host does; without one the host material draws nothing.

## Input

- A ray hit on the surface maps through the texture coordinates of the hit triangle to a point of the hosted visual (`Viewport2DVisual3D.GetIntersectionInfo` of WPF). `UIElement.InputHitTest` continues the hit test inside the hosted visual at that point, so the element under the pointer is the target. A transparent area falls back to the viewport control.
- `Mouse.GetPosition`, `MouseEventArgs.GetPosition`, `TranslatePoint`, `PointToScreen` and `PointFromScreen` convert between the window and a hosted element through the projection of the surface (and back through a ray). `TransformToAncestor`, `TransformToDescendant` and `TransformToVisual` return a general transform that crosses the surface; `Visual.TransformToAncestor(Visual3D)` returns a `GeneralTransform2DTo3D` that ends in the coordinates of the 3D ancestor.
- Routed events raised on a hosted element tunnel and bubble through the surface to the viewport control and its ancestors; mouse over state, mouse enter and leave, mouse capture and keyboard focus follow the same chain (covered by `Viewport2DVisual3DTests`). `IsVisible` of a hosted element is computed from the viewport control that shows the surface.

## Window input and tree services

- `WindowInputDispatcher` finds the element under a window position through the same ray mapping as `UIElement.InputHitTest` (one call, no second copy of the mapping): when the pointer is over a `Viewport3D`, the element that the surface shows at that point is the target. Hover, press, release, wheel, capture and the other buttons use it, and the position that a target receives goes through `TransformToDescendant` of the window root, so it is in the coordinates of the hosted element. The walks up from a target (enabled state, window membership, focus, detached capture) continue above the root of a hosted tree through the surface and the viewport. Stylus and touch of a platform window arrive as the same pointer calls, so they share this path; the cursor is queried from the element under the pointer and shown by the presentation source of the window.
- `IsEnabled` of a hosted element follows the element that shows the viewport: the surface listens to `IsEnabledChanged` of the nearest element above the viewport and coerces `IsEnabled` of the hosted root again. An element that is disabled itself stays disabled.
- `PresentationSource.FromVisual` finds the source of a hosted element by the top of the tree above the surface, and `SourceChanged` reaches hosted elements when a window takes the tree or the surface gets or loses its visual.
- A hosted `FrameworkElement` is loaded with the window that shows its viewport (`IsLoaded`, `Loaded`) and unloaded when the window closes, the viewport leaves the tree, the surface leaves the viewport or the surface lets the element go, in the order of the viewport tree. `IsVisible` follows the viewport control.
- Tab, Shift+Tab, Ctrl+Tab and the arrow keys walk into the hosted tree after the viewport control and out of it, because the walks of `KeyboardNavigation` continue through the surface (parents above a hosted root, and the hosted roots as the children of the viewport). Directional navigation uses the bounds of a hosted element in the window, which go through the projection of the surface.

## Caching options

`RenderOptions.CachingHint`, `CacheInvalidationThresholdMinimum` and `CacheInvalidationThresholdMaximum` set on the surface (they are owned by the surface as in WPF) are copied to an internal `VisualBrush` that is the brush of the host material of the copy, with the hosted visual as its visual. A `BitmapCache` in `CacheMode` makes an internal `BitmapCacheBrush` with that cache the brush instead, and removing it restores the visual brush. RPF paints the host material from its own texture, so the hints do not change when the image is rendered; they are carried and visible on the brush. As in WPF, a `BitmapCache` also puts a dummy `ContainerVisual` between the surface and the hosted visual: `VisualTreeHelper.GetParent` of the hosted visual is the dummy, the parent of the dummy is the surface, and `VisualTreeHelper.GetChild(surface, 0)` still returns the hosted visual itself. Layout, inherited values, enabled state, hit testing, input routing and navigation reach the hosted tree through the dummy. Removing the cache removes the dummy and the surface is the parent again.

## Not covered

- Stylus and touch reach hosted elements through the same dispatcher calls as the mouse; no test drives the native touch packets over a surface.
- A hosted visual that is not a `UIElement` has no focus of its own.
- A bitmap cache on the surface changes the brush only: the image is still rendered by the fixed rule above.
- The hosted visual is drawn at its own origin; content whose outer bounds start away from the origin is clipped.

Verified on Linux. Not verified on Windows or macOS.
