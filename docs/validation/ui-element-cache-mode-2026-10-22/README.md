# UIElement CacheMode validation — 22 October 2026

The canonical CacheMode property and identifier now use null-default owner
UIPropertyMetadata. Assignment, clearing and mutable child changes request resource
presentation without invalidating retained OnRender commands or layout. Existing
Freezable ownership delivers and detaches notifications. See
[behavior and limits](../../ui-element-cache-mode.md).

The integrated Linux net10.0 Presentation build passes with zero warnings/errors.
All 59 selected tests pass: UIElementCacheModeTests 6 (including scalar and
property-element presentation XAML), RetainedOnRenderTests 6,
BitmapCacheBrushTests 5, BitmapCacheTests 6, BitmapCacheBrushLayoutTests 19,
VisualBrushLayoutTests 10, VisualBrushNativeRootTests 6 and RenderTextOptionsXamlTests 1.
Receipts accompany this file.

The [C# auditor](SurfaceAudit.cs) and [project](Audit.csproj) compare only CacheMode's
field/property/accessors on UIElement and the full scoped declarations of the two
selected brush types against Microsoft.WindowsDesktop.App.Ref 10.0.13.
[No missing/extra symbols](surface.json) are found. The utility also supports a
GetDrawing projection used by the next section. Most custom attributes, recursive
annotations, physical identity and runtime equivalence are excluded. This does not
certify UIElement's entire API or a persistent ordinary-element raster cache.
SDK/settings-only migration and assembly identities remain unchanged; historical
inventory totals are not regenerated.

```sh
dotnet build tests/RPF.Presentation.Tests -f net10.0 --no-restore
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/UIElementCacheModeTests/*'
```
