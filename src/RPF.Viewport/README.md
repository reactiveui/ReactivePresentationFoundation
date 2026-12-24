# RPF.Viewport

This package draws `Viewport3D` 3D scenes in portable RPF apps. It renders on the processor.

## When you need it

`ReactiveUI.RPF.Sdk` adds it to portable executable projects. Set `RPFEnableViewport3D` to `false` to leave it out. You write ordinary `Viewport3D` XAML or C#.

## Limits

- Large scenes can be slow, because the graphics card is not used.
- Materials must use an opaque `SolidColorBrush`. Other brushes raise an error. Use `Viewport2DVisual3D` to put controls or images on a surface.
- It does not sort see-through surfaces or smooth jagged edges.

## Documentation

- [Viewport3D](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/controls/viewport-3d.md)

## License

MIT license. External libraries keep their own licenses.
