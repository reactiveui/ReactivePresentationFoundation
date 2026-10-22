# DrawingImage playback on Skia

The Skia renderer now reads DrawingImage resources from ordinary image commands. It maps the live drawing bounds, including a nonzero origin, into the destination rectangle and clips to that destination. Empty content and zero-area destinations draw nothing. Shared acyclic resource graphs are supported; active cycles are rejected before recursively evaluating drawing bounds.

Supported graphs contain GeometryDrawing, ImageDrawing, VideoDrawing and DrawingGroup. Groups apply transforms and geometry clips, then composite all children through a single opacity layer. Nested vector and bitmap images use their own destination mapping. Video nodes use the existing media-frame lease path; an available media provider and current frame are still required. Playback reads current resource values on each render rather than caching a stale rasterized vector graph.

Every image/group canvas scope restores its previous state even if rendering throws. Unsupported drawing types, opacity masks, nonempty guidelines, legacy bitmap effects and nonfinite opacity/coordinate mappings produce explicit NotSupportedException. These are bounded backend capabilities, not complete WPF composition, device-pixel snapping or native-effect parity. The attached RenderOptions/TextOptions preferences are stored but are not consumed by this playback implementation.

Pixel tests cover live brush changes, nonzero source bounds, nested image transforms/clipping, composited opacity, resource cycles and canvas-state restoration. The opacity test permits one channel quantization step for Skia offscreen composition while requiring overlap and non-overlap pixels to be identical. Existing image and RGBA pixel tests remain separate regression coverage.

Automatic invalidation of every retained resource/media graph, complete text/glyph drawings, arbitrary masks/effects and cross-platform native decoder parity remain open. SDK/settings-only migration is unchanged.
