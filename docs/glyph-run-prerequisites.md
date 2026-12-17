# GlyphRun implementation prerequisites

Status: `System.Windows.Media.GlyphRun` and `GlyphTypeface` are unimplemented.
This investigation adds no placeholder product types and makes no API parity claim.

## Contract evidence

The pinned reference is `Microsoft.WindowsDesktop.App.Ref` **10.0.13**, assembly
`PresentationCore`, under `artifacts/verification-packages/`. Its DLL SHA-256 is
`bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5`; its XML SHA-256 is
`df0f1535c4b824f77edd459112fe4ac5d5d7cf45419e4c9394f695bac6c4e2e0`.
The repository's PE-derived declaration inventory is
`validation/ApiBaselineV134/capture/audit/reference-declarations.jsonl.gz` (removed in the repository cleanup; in Git history).

Primary implementation sources:

- [GlyphRun, dotnet/wpf v10.0.13](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/GlyphRun.cs)
- [GlyphTypeface, dotnet/wpf v10.0.13](https://github.com/dotnet/wpf/blob/v10.0.13/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/GlyphTypeface.cs)

`GlyphRun` is a public, nonsealed class deriving from `object` and implementing
`ISupportInitialize`. It has no declared protected surface and does not implement
`IDisposable`. Its four constructors are the parameterless constructor, the
`float pixelsPerDip` constructor, and two full constructors. The full constructor
parameters are, in order:

```csharp
GlyphTypeface glyphTypeface, int bidiLevel, bool isSideways,
double renderingEmSize, float pixelsPerDip,
IList<ushort> glyphIndices, Point baselineOrigin,
IList<double> advanceWidths, IList<Point> glyphOffsets,
IList<char> characters, string deviceFontName,
IList<ushort> clusterMap, IList<bool> caretStops, XmlLanguage language
```

The older full overload omits `pixelsPerDip`. The parameterless and older full
overloads are obsolete with message `Use the PixelsPerDip override` and
`error: false`.

The seven public methods are `BuildGeometry()`, `ComputeAlignmentBox()`,
`ComputeInkBoundingBox()`, `GetCaretCharacterHitFromDistance(double, out bool)`,
`GetDistanceFromCaretCharacterHit(CharacterHit)`,
`GetNextCaretCharacterHit(CharacterHit)`, and
`GetPreviousCaretCharacterHit(CharacterHit)`.

The fifteen properties are `AdvanceWidths`, `BaselineOrigin`, `BidiLevel`,
`CaretStops`, `Characters`, `ClusterMap`, `DeviceFontName`, `FontRenderingEmSize`,
`GlyphIndices`, `GlyphOffsets`, `GlyphTypeface`, `IsHitTestable`, `IsSideways`,
`Language`, and `PixelsPerDip`. Only `IsHitTestable` lacks a setter. The remaining
setters are initialization-only; public setters do not imply unrestricted
postconstruction mutation. The list properties use `IList<T>`, not concrete or
read-only collection types.

## Initialization and measurement requirements

`BeginInit` and `EndInit` are explicit interface implementations. Property reads
require successful initialization, while property writes require an active
initialization. Repeated or nested initialization fails. An unsuccessful
`EndInit` leaves the object initializing so the caller can repair its properties
and retry. Full constructors initialize immediately. The source retains supplied
list references in the full constructor; it does not make defensive read-only
copies. `EndInit` converts advance widths and offsets to its internal ideal-mode
storage, so the two construction paths require deliberate fidelity checks.

Validation includes a nonnull typeface, nonempty glyph indices (at most 65,535),
one advance width per glyph, nonnegative non-NaN rendering size, consistent
nonempty offsets, and consistent character/cluster/caret counts. A nonempty
cluster map accompanying characters starts at zero, is nondecreasing, and points
within the glyph sequence. Sideways runs with an odd bidi level are rejected.
The source does not justify adding broad finite-value or positive-DPI checks.

Both bounding methods return rectangles relative to the glyph run origin.
`ComputeAlignmentBox` uses the typeface's actual normalized baseline and height,
the rendering size, total supplied advance, bidi parity, and sideways placement.
`ComputeInkBoundingBox` obtains actual glyph metrics, including side bearings
and vertical metrics, and incorporates glyph offsets and direction. Advance
width rectangles cannot substitute for ink bounds. `BuildGeometry` requires real
glyph outlines. A containing drawing offsets ink bounds by `BaselineOrigin`.

## Missing foundation

Core already supplies `CharacterHit`, `Geometry`, `XmlLanguage`, font value types,
and the glyph-list converters. It does not supply `GlyphTypeface` or a core font
file reader exposing glyph metrics and outlines. `RPF.Wpf.Skia` has backend font
selection, but that does not provide the core public typeface contract.

The canonical `GlyphTypeface` is itself a substantial public type: three
constructors, five declared public methods (including equality/hash overrides),
and thirty-nine properties. Its operational contract includes URI-based
OTF/TTF/TTC face loading, style simulation, font stream access, cmap lookup,
normalized horizontal and vertical glyph metrics, localized font metadata,
embedding rights, glyph outlines, and font subsetting. Only `FontUri` and
`StyleSimulations` have public setters, guarded by initialization state.

A complete GlyphRun change therefore needs a real managed or Rust font engine
with appropriate font-format coverage, resource lifetime, and error behavior,
followed by the public `GlyphTypeface` implementation. Neither invented font
metrics, empty outlines, unconditional empty ink bounds, nor unsupported-method
stubs satisfy this prerequisite. Until then, consumers whose public signatures
require `GlyphRun` must remain unimplemented as well.
