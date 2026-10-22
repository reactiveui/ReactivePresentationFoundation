# Legacy bitmap effect scopes

`DrawingContext.PushEffect(BitmapEffect effect, BitmapEffectInput effectInput)`
retains the WPF compatibility API and its obsolete diagnostic. The bitmap effect
pipeline is retired: these scopes do not change pixels, bounds, or point hits,
and never call custom unmanaged effect extension methods.

Every push establishes a paired scope, even when the effect is null. A null input
becomes a new `BitmapEffectInput` once per push. Explicit effect and input objects
remain shared resources in recorded commands and queried `DrawingGroup` nodes.
Context access and lifetime checks precede resource validation. `Pop` restores the
surrounding transform and clip state, and closing balances outstanding scopes.

Compatibility sources are pinned to WPF v10.0.13:

- [DrawingContext API](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/DrawingContext.cs#L390)
- [DrawingDrawingContext normalization](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/DrawingDrawingContext.cs#L936)
- [DrawingGroup resource serialization](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/DrawingGroup.cs#L499)

Focused tests cover obsolete metadata, null normalization, pairing, retained query
identity, dispatcher access, and unchanged rendering. Validation results are
reported separately after the repository test run.
