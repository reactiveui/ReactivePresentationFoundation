# Desktop Viewport3D

`RPF.Viewport.Rust` renders Viewport3D scenes with a managed software rasterizer. There is no native renderer, no Rust code and no GPU dependency in this path. The package keeps its name for compatibility.

## What it renders

The supported slice covers indexed triangle meshes, a depth buffer, supplied camera and world matrices, provided or flat normals, separate front and back materials, ambient, directional, point and spot lights, and opaque image textures. Clipping happens in clip space. Attributes are interpolated with perspective correction, depth uses a less-than test, and edges follow the top-left fill rule. Output is sRGB encoded.

Content the rasterizer cannot draw returns an explicit error before it replaces an existing good resource: transparency, repeated or reordered material layers, and singular or projective transforms. A blank frame is never reported as a successful render.

## Lifetime and limits

- Resource handles carry device generations and increasing revisions. Uploads and scene deltas publish as a whole. A failed transfer keeps the existing resources.
- Each viewport has its own scene, camera, lights, resize state and a bounded set of frame slots.
- Acquired images are top-first BGRA8 with premultiplied alpha. They are separate from the media engine's straight RGBA frames.
- Every call for a context, including frame release, must come from the thread that created it. Destroying a context invalidates scene calls at once. Frames already acquired keep their pixels and budget charge until released.
- Memory budgets count the retained resource and frame payloads. They do not count allocator overhead.
- Not supported: transparency sorting, MSAA, arbitrary brushes, GPU ID picking and native-window composition.

## GPU use elsewhere

Window presentation, not Viewport3D, uses the GPU. `RPF.Gpu` brings up Vulkan on Linux, Direct3D 12 on Windows and Metal on macOS and gives SkiaSharp a `GRContext`. Set `RPF_RENDERER=cpu` to force the CPU path. Viewport3D does not use that device yet.

## Tests

`tests/RPF.Viewport.Rust.Tests` checks known pixel and depth results, clipping, transforms, lighting, textures, handle epochs, budgets, thread rules and context destruction. They run on every target framework and need no graphics hardware.

## Licensing

The rasterizer is RPF-authored and MIT-licensed. No Microsoft WPF implementation was used.
