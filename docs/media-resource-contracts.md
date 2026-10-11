# WPF media resource contracts

RPF supplies managed WPF media resource APIs in `System.Windows.Media`. Applications continue to use the RPF SDK and project settings migration; these additions require no application-specific replacement namespace.

## Transform markup

`TransformConverter` and `Converters.TransformValueSerializer` use the WPF conversion contract. `Transform` carries their discovery attributes. A `MatrixTransform` can serialize as scalar matrix text only when it can freeze. Other transforms format as their full object type names and cannot serialize as scalar markup. Parsing uses invariant numeric syntax; converter formatting honors the supplied culture, while value serialization uses en-US markup syntax.

Conversion contexts affect eligibility. A context containing an unrelated object is rejected by `CanConvertTo`; unsupported context-bound scalar conversion throws. Contextless object formatting does not imply a scalar roundtrip is available.

The contract is checked against the .NET 10 WPF reference assembly and the [official generated converter](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/TransformConverter.cs). Focused coverage is in `TransformMarkupParityTests`.

## Bitmap cache resources

`CacheMode`, `BitmapCache`, `CacheModeConverter` and `Converters.CacheModeValueSerializer` supply the managed description and markup contracts. BitmapCache has a default scale of one and disabled ClearType/pixel snapping. Its scale accepts every double, including negative and nonfinite values, as WPF supplies no validation callback. Cloning and freezing use the Freezable resource graph.

The exact scalar input token is `BitmapCache`. WPF does not support complete scalar output for cache modes: the value serializer refuses these values, while contextless converter output is the full type name and does not roundtrip. These behaviors follow the [official cache-mode converter](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/CacheModeConverter.cs), and are covered by `BitmapCacheTests`.

These types store configuration. Native compositor bitmap caching and visual cache attachment are separate work; these additions do not enable a renderer cache.

## Drawing and guideline resources

`Drawing` supplies the abstract Freezable resource contract and rendered bounds. `GeometryDrawing` retains nullable brush, pen and geometry dependency properties. Empty geometry or absent fill/stroke brushes produces empty bounds. A transparent brush still counts as present; visible content delegates to the existing geometry render-bounds implementation, so its geometric approximation limits also apply here.

`GuidelineSet` owns independent X/Y DoubleCollections by default. A shared frozen metadata prototype creates separate mutable collections for each owner and axis. Array construction copies non-null arrays and accepts all coordinates, including nonfinite values. Both properties remain settable, including direct null assignment, to retain the WPF API. Narrow analyzer suppressions explain those canonical setters.

The implementation follows the [WPF bounds walker](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/BoundsDrawingContextWalker.cs) and guideline resource behavior. `GeometryDrawingGuidelineSetTests` covers visibility, live child mutations, default ownership, copies and freezing. DrawingContext retained-drawing playback and renderer guideline application remain separate work.

## Drawing collections

`DrawingCollection` implements the canonical generic and nongeneric list contracts and nested value-type Enumerator. Duplicate references retain child ownership until every occurrence is removed. Structural mutations invalidate enumeration, including same-value index assignment and empty Clear; child property mutations preserve enumeration. Mutable graph copies duplicate slots independently; frozen copies can retain already-frozen children.

Generic and nongeneric entry validation follow their distinct WPF exception contracts. Copies validate destination bounds, rank and element compatibility. The [official collection implementation](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Generated/DrawingCollection.cs) and pinned reference declarations guide the implementation. `DrawingCollectionTests` covers ownership, cloning, freezing, enumeration and copy validation. Internal native composition callbacks require future compositor consumers.
