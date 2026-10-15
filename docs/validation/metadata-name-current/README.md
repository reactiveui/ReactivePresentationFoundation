# Current metadata and Name admission

The fresh source clone is based on published commit `d2d3c54332c02717e9cb6f92e5d4f6804db40f1b`, with the existing Header/Template work, the eight frozen Resource/Binding source and test files, the frozen metadata prerequisite, and the separately frozen Name feature. `FrameworkElement.cs` was merged against the Name stage original so the resource refresh change remains alongside the Name dependency-property wrapper. Alignment and Menu work are excluded.

The original metadata 61-file manifest remains `86dd9b593e401094e7870cb8e9b0db7f69ccdf234b88a90bd4134dcac580518a`; the original Name 66-file manifest remains `bbed71d861714523abff303a0d7604917c5075a233d8a56f0241acb308138fa3`. Neither stage was changed. The root worktree was not written by this admission.

All product dependencies are built coherently from this fresh source. The readonly `DependencyProperty.UnsetValue` field is retained without a legacy getter bridge. Repository analyzers, documentation, style and warnings as errors remain active. The .NET 10 Presentation suite passes 1,053 cases, WindowsBase passes 117, Core passes 27, and the selected SDK initialization/generated-code class passes four.

Pinned public declaration tables confirm `UIPropertyMetadata` inherits `PropertyMetadata.Merge` and does not declare its own public/protected override in the reference. The public docs examined do not establish how `IsAnimationProhibited` merges when overriding metadata or adding an owner; inherited-true versus explicit-false behavior is unverified. No speculative merge correction was applied. `FrameworkPropertyMetadata` remains an existing partial contract: its sealed candidate declaration and absent protected Merge override differ from the pinned reference. These scoped results do not establish complete metadata or WPF compatibility.

The Name fixture's historical signature backlog remains: `UIElementCollection.Add` must return an integer, `Style.Setters` must return `SetterBaseCollection`, and `FrameworkElement.SetBinding` needs the `BindingBase`/`BindingExpressionBase` signature. Automatic compiler namescope registration is still partial. Those APIs were not expanded during this admission.

The scope is Linux x64 .NET 10 and the selected RPF runtime/compiler fixtures. No Microsoft WPF runtime, native window, packaged SDK consumer, .NET 8/9/11, Windows, or macOS result is implied.

Freshly compiled genuine-reference fixtures and the unchanged frozen genuine-reference fixtures both return `31` from each metadata/Name probe. The unchanged frozen metadata and Name lookup fixtures each observe zero allocation for 4,096 warmed operations. `metadata-closure-audit.json` and `name-closure-audit.json` report a public static readonly sentinel field and no legacy `get_UnsetValue` references. WindowsBase, Presentation, and SDK executable closures also pass the same audit. Core has no sentinel dependency. Complete retained output hashes and stable before/after source hashes identify the tested artifacts.

The reference projects restore `Microsoft.WindowsDesktop.App.Ref` exactly at `10.0.13`. `reference-inputs.sha256` matches the historical clean-room input pins. `public-declarations.json` contains only declaration-table observations made by the retained standalone C# reader.

For publication, exact XML/TRX text uses a `.txt` suffix and genuine compiled C# fixtures use `.dll.base64.txt` archives. [The mapping](../framework-element-name/publication-mapping.json) records original paths and byte hashes. Decode fixture archives with C# Convert.FromBase64String before replay; the supplied projects also provide the complete genuine-reference fixture source. Historical executed paths and manifests retain their original identities.
