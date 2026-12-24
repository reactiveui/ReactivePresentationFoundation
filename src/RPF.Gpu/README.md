# RPF.Gpu

This package creates SkiaSharp drawing contexts on the graphics card, through Vulkan, Direct3D 12 or Metal.

## When you need it

You do not add it for an RPF app. `RPF.Platform` brings it in. Add it by hand to draw off screen with SkiaSharp.

## Create a surface

```csharp
using RPF.Gpu;
using SkiaSharp;

using var gpu = GpuContextFactory.TryCreate(allowSoftware: false);
if (gpu is not null)
{
    using var surface = gpu.CreateSurface(640, 480);
    surface.Canvas.Clear(SKColors.White);
    gpu.Context.Flush();
}
```

`TryCreate` returns `null` when no graphics backend can start.

## Limits

- The backends you get depend on the operating system and its graphics drivers.

## Documentation

- [Graphics](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/graphics/README.md)

## License

MIT license. External libraries keep their own licenses.
