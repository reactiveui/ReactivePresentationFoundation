# DrawingBrush rendering in the Skia backend

`DrawingBrush` paints a live retained `Drawing` graph into an offscreen raster tile. Changes to the drawing resources are observed on subsequent visual playback. The source bounds retain their original coordinate origin; they are not assumed to begin at zero.

`Viewbox` selects source content and `Viewport` places the tile in the painted bounds. Both support absolute and relative mapping units. `Stretch` and horizontal/vertical alignment control the content inside the viewport. Uncovered padding is transparent. `TileMode.None`, `Tile`, `FlipX`, `FlipY`, and `FlipXY` share the image-brush tile mapping path. Brush opacity, absolute transform, and relative transform apply to the mapped result.

The drawing graph uses the existing Skia drawing playback implementation:

- `GeometryDrawing` uses the backend's supported geometry, brush, and pen rendering.
- `ImageDrawing` uses supported raster and drawing image sources.
- `VideoDrawing` follows the existing video playback behavior and its backend limitations; a drawing brush does not add video decoding or unsupported media capabilities.
- `DrawingGroup` supports nested children, transforms, clipping, and group opacity. Group opacity composites overlapping children as a group.

Existing backend restrictions still apply, including unsupported drawing composition features such as group opacity masks. Null drawings, empty bounds, and unusable mapping rectangles paint transparently. Cyclic drawing groups and recursive drawing-brush resource graphs are rejected instead of recursively evaluating bounds or rendering indefinitely. Renderer and recursion state are restored after failure so subsequent valid playback can proceed.

Rasterization is bounded to a maximum tile edge of 2048 pixels, with larger viewports scaled down while retaining their mapping size. Nested drawing brushes are limited to 64 active brushes. Tiles being rasterized concurrently are limited to 16,777,216 pixels (64 MiB of RGBA storage). Shader references, group-opacity layers, decoded images and native working storage are additional. Large or deeply nested content can therefore be downsampled or rejected rather than rendered at arbitrary resolution.

`DrawingBrushRenderingTests` verifies nonzero source origins, absolute viewbox cropping, uniform padding, repeated and mirrored tiles, group and brush transforms/opacity, transparent empty content, and rejection followed by recovery for drawing and brush cycles through `DrawingVisual` and `SkiaVisualRenderer`.
