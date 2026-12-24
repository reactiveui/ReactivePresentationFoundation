# RPF.Rendering

This package defines a small frame renderer: `IFrameRenderer`, `FrameColor` and `FrameRectangle`. It has no SkiaSharp dependency.

## When you need it

Add it by hand to write your own renderer, or to use one without depending on its library. `RPF.Rendering.Skia` is a ready renderer.

## Use any renderer

```csharp
using RPF.Rendering;

static byte[] RenderBlank(IFrameRenderer renderer) =>
    renderer.RenderPng(200, 100, new FrameColor(255, 255, 255, 255), []);
```

## Limits

- It draws filled rectangles only. It does not draw RPF controls.

## Documentation

- [Graphics](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/graphics/README.md)

## License

MIT license. External libraries keep their own licenses.
