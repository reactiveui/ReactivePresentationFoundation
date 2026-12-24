# RPF.Rendering.Skia

This package draws simple frames to PNG with SkiaSharp, on the processor and without a window.

## When you need it

Add it by hand. It implements the `RPF.Rendering` contracts. To draw RPF controls, use `RPF.Wpf.Skia`.

## Render a rectangle to PNG

```csharp
using RPF.Rendering;
using RPF.Rendering.Skia;

var renderer = new SkiaFrameRenderer();
var white = new FrameColor(255, 255, 255, 255);
var blue = new FrameColor(30, 90, 200, 255);
byte[] png = renderer.RenderPng(200, 100, white, [new FrameRectangle(20, 20, 80, 40, blue)]);
```

## Limits

- It draws filled rectangles only.

## Documentation

- [Graphics](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/graphics/README.md)

## License

MIT license. External libraries keep their own licenses.
SkiaSharp is MIT licensed.
