# RPF.Wpf.Skia

This package draws RPF visuals with SkiaSharp. It also measures text, decodes images and does hit testing.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects. Add it by hand to render visuals in your own host.

## Render a visual to pixels

Arrange the element first, then rasterize it.

```csharp
using System.Windows;
using RPF.Wpf.Skia;

element.Measure(new Size(200, 100));
element.Arrange(new Rect(0, 0, 200, 100));
var pixels = new byte[200 * 100 * 4];
new SkiaVisualRasterizer().Rasterize(element, pixels, 200, 100, 96, 96);
```

## Limits

- Text uses the fonts on the computer. Linux finds them through Fontconfig, or through the `RPF_FONT_PATH` environment variables.

## Documentation

- [Graphics](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/graphics/README.md)
- [Set up Linux](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/getting-started/linux-setup.md)

## License

MIT license. External libraries keep their own licenses.
SkiaSharp is MIT licensed.
