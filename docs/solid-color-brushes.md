# Solid-color paint resources

Portable `Brush` derives from `Animatable` and `Freezable`; `SolidColorBrush`
stores its Color and Opacity in dependency properties. Mutable brushes belong
to their creating dispatcher. Freeze an eligible brush before sharing it with
another thread, or make a mutable copy on that thread.

```csharp
var paint = new SolidColorBrush(Colors.Red) { Opacity = 0.5 };
var independent = paint.Clone();
paint.Freeze();
```

Opacity must be finite and between zero and one. The same validation applies to
direct dependency-property assignments and animation output. Clone copies base
assignments; CloneCurrentValue copies effective values without attached clocks.
See [leaf animations](animation-foundation.md) and [Freezable resources](freezable.md).

Named resources such as `Brushes.Red` are cached, frozen and dispatcher-independent.
Clone a named brush before editing it. Framework paint defaults are frozen before
sharing; editor history uses genuine resource copies rather than shallow paint copies.

Retained DrawingVisual commands keep their original brushes. A color or opacity
change invalidates each live owner, and replay uses the current paint values.
Listeners are deduplicated by brush identity, detach when commands are replaced,
and hold drawing owners weakly. Ordinary control dependency properties also observe
shared Freezable changes. The rendering checks cover actual changed pixels and alpha.

Default text formatting produces `#AARRGGBB`. Explicit IFormattable formatting
produces alpha and linear RGB component text, using culture-appropriate separators.
The underlying Color representation still stores byte channels; extended scRGB and
ColorContext storage and parsing are separate work.

## Validation and remaining work

Strict Release builds pass with zero warnings and errors, with all 778 presentation
and 131 Skia tests passing per runtime on Linux across .NET 8–11.
Six brush-resource and four retained-rendering cases cover typed properties,
validation, copying/freezing, foreign-thread access, weak lifetime, animation values,
paint replacement and raster output. The separate material-sharing cases belong to
the Media3D scene foundation. Windows and macOS reference execution remains pending.

Brush Transform/RelativeTransform, gradients, tile/image/video brushes, BrushConverter
and the SolidColorBrush BAML deserialization protocol remain absent. These resources
are a partial solid-color implementation, not complete WPF brush compatibility.
The public ancestry and member contracts were checked against reference metadata;
the implementation was independently authored without Microsoft implementation code.
