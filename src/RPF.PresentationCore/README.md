# RPF.PresentationCore

This package is RPF's `PresentationCore` assembly: visuals, input, drawing, imaging and media types in the `System.Windows` namespaces.

## When you need it

`ReactiveUI.RPF.Sdk` adds it through `RPF.PresentationFramework` in portable `UseWPF` projects.

## Draw a rectangle

```csharp
using System.Windows;
using System.Windows.Media;

var visual = new DrawingVisual();
using (DrawingContext context = visual.RenderOpen())
{
    context.DrawRectangle(Brushes.CornflowerBlue, null, new Rect(0, 0, 100, 50));
}
```

## Limits

- RPF is a development preview. Some WPF behavior is partial.
- It does not draw or open windows by itself. The renderer and platform packages do that.

## Documentation

- [Graphics](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/graphics/README.md)
- [Fundamentals](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/fundamentals/README.md)

## License

MIT license. External libraries keep their own licenses.
Its JPEG XR decoder is a C# port of Microsoft's jxrlib (BSD 2-Clause). The package holds the notice in `licenses/`.
