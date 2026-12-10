# RPF architecture and compatibility

The [managed contract cohort](validation/managed-contracts-2026-10-18/README.md) covers three PresentationCore inertia wrappers plus AngleUtil, ValueSource and its internal enum, XML attribute dependency properties, the hierarchical virtualization interface and ValidationError alignment. Its full builds, 63 focused tests, 210/210 lines and 76/76 branches are scoped evidence. All seven public types match genuine runtime metadata; XmlAttributeProperties retains its failed reference-only BeforeFieldInit comparison. The genuine oracle's three PresentationCore initialization failures remain visible; native integration and complete virtualization are unverified.

The [WPF enum declaration guide](wpf-enum-contracts.md) records six WindowsBase enums with verified names, values, attributes and assembly identity. Its runtime comparison checks metadata; it does not exercise Windows services.

RPF is a development preview. Application XAML and C# keep familiar `System.Windows` namespaces. Portable source and binary compatibility currently cover a defined subset. The compatibility host can run unchanged WPF binaries when their required APIs and compiled markup are supported; arbitrary control libraries still require validation.

## SDK selection

`ReactiveUI.RPF.Sdk` preserves Microsoft's WPF runtime and markup compiler for Windows builds. Visual Studio 2026 was checked with the SDK-swapped window sample and the reusable UserControl library: both rendered in the XAML designer without reported XAML issues. The SDK detects the Windows host even when Visual Studio leaves MSBuild's `OS` property empty. Installed desktop tooling and a restored SDK remain prerequisites.

Linux and macOS select the portable C# runtime, independently authored XML XAML compiler, SkiaSharp 4 renderer and Rust window host. `-p:RPFBackend=Portable` exercises this path on Windows. `RPFBackend=WindowsWpf` explicitly selects native Windows WPF.

The portable compiler generates InitializeComponent, named fields and application startup. Unsupported XAML reports file and line diagnostics. A separate C# BAML loader hydrates supported records from existing compiled resources, including element/property records, names and component connections. It does not yet implement the full BAML protocol. Missing APIs cause compilation errors; Windows-specific external interop still needs developer review.

The blanket portable compatibility notice is informational. Actual unsupported features retain warnings or errors. Portable base Application construction publishes the actual singleton before the derived body; Current returns null before construction. Owner activation defers resource notification until the completed application is ready for initialization. Custom entry points should call `RPF.Presentation.PresentationRuntime.ActivateApplication(app)` before markup initialization; Run and the generated entry point also activate. See [constructor ownership and its remaining parity limits](application-construction-lifetime.md).

MinVer derives package versions from `v`-prefixed Git tags and commit height, with a `0.1` minimum and `preview.0` prerelease identifiers. The SDK's packaged version is baked into its runtime dependency references. Build tooling generates sample SDK resolution and package versions from the actual SDK package, avoiding mismatched development versions.

## Composition

| Component | Responsibility |
| --- | --- |
| RPF.Core | Reactive property storage using ReactiveUI.Primitives |
| RPF.WindowsBase.Canonical | Real dependency-property, Freezable, geometry and dispatcher definitions in public-signed WindowsBase 10 |
| RPF.WindowsBase | Unsigned legacy assembly forwarding old type routes to WindowsBase and PresentationFramework |
| RPF.PresentationCore | Visuals, drawing contracts and input/events |
| RPF.PresentationFramework | Application, window, layout, templates and binding |
| [RPF.Ribbon](../src/RPF.Ribbon/README.md) | Explicitly referenced RibbonControlLength, RibbonControlLengthConverter and RibbonControlLengthUnitType contracts under System.Windows.Controls.Ribbon; Ribbon controls and UI remain unsupported |
| [RPF.Input.Manipulations](../src/RPF.Input.Manipulations/README.md) | BCL-only canonical manipulation/inertia processors, parameter and behavior types, deltas, velocities and event payloads; [actual-source acceptance](validation/manipulations-processors-2026-10-17/README.md) covers all 15 types/171 rows and 11,684 genuine observations on Linux/.NET 10. All four TFMs build; strict other-TFM metadata retains BCL version differences. Fresh full SDK/package delivery, native manipulation and gesture integration remain pending |
| RPF.Wpf.Compatibility | Isolated assembly loading for unchanged WPF references |
| RPF.WindowsBase.Facade | Dependency-only compatibility package; four framework placeholders and no DLL |
| RPF.Baml / RPF.System.Xaml | Compiled resource loading and component connection contracts |
| RPF.Reactive | Primitives observation and UI scheduling adapters for both backends |
| RPF.Wpf.Skia | CPU rendering, text measurement and hit testing |
| RPF.Platform | Managed lifecycle, dispatcher pumping and frame submission |
| RPF.Linux.DBus | Optional managed Linux D-Bus transport, explicit connection ownership and protocol/service access through Tmds.DBus.Protocol |
| Rust crates | Fixed-width native geometry and window/pixel ABI |

Public WPF-shaped types retain necessary API inheritance. Internal stores and platform services use composition. All first-party native code is Rust; Skia remains an external dependency.

The [foundation ownership and migration guide](foundation-ownership.md) explains the migrated package IDs, assembly identities and three retired noncanonical routes. The source is installed in the main working tree. Separately pinned foundation/Compatibility builds pass for all four TFMs. The eight-ID `0.0.0-preview.2669` graph and 16 build/reference/deps/publish inventories pass, with four expected canonical-only PF negatives; package runtime, package legacy-caller and SDK evaluation gates pass. Actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. The complete 22-package native release, Windows execution and full WPF parity remain pending. This does not announce a published package set.

## Portable limits

The original fixture uses App.xaml, x:Class, StartupUri, Grid, Border, StackPanel, TextBlock, Button, control templates, routed click and INPC binding. The compatibility fixture adds a separately compiled UserControl library, merged resource dictionaries, component resource URIs, explicit and implicit styles, setters, TemplateBinding, DataTemplate, ContentControl, Label, ItemsControl and CheckBox. Resource lookup searches element ancestors and application resources. Dynamic resource replacements and effective dependency-property changes remain observable through the reactive core. Local property values take precedence over style setters.

Keyboard events, Unicode text input, focus traversal and TextBox editing are supported. Bindings support two-way transfer, source update triggers, converters and nested paths. Styles and control templates support property/data triggers and their multi-condition variants, with local values above template and style layers. UI scheduling uses ReactiveUI.Primitives ISequencer and the owning dispatcher, with monotonic deadlines, priorities and cancellation.

Flow content supports explicit `FrameworkContentElement.Style` setters, `BasedOn` and local-value restoration when a style is cleared. Hyperlinks use blue foreground and underline defaults, with gray foreground when the owning RichTextBox disables document interaction. Local formatting and explicit style setters take precedence, and observing the foreground reports its effective initial value and subsequent changes. Content-style trigger and resource lookup support remains incomplete.

Text decorations and backgrounds retain their native, noninheriting property semantics. The renderer separately applies ancestor visual ranges, including combined underline and strikethrough, and selection snapshots preserve those ranges during rich transfers. Nested HTML formatting is materialized during import; HTML and RTF roundtrip regressions cover background and decoration preservation. These checks currently run locally on Windows; current Linux/macOS execution still requires working CI runners.

These features cover a defined subset. Animations, full dependency-property precedence, arbitrary markup extensions, complete BAML, documents, printing, media, 3D, effects, IME, accessibility, modal windows and Windows interop need further implementation. TextBox still lacks complete clipboard, undo, wrapping and text-layout parity. `ItemsControl` remains a nonselecting base with no virtualization; the partial `ListBox` implementation adds selection over realized items but has no virtualization, `ItemsPresenter`, `ItemContainerGenerator`, or automatic selected-item scrolling. The partial `TabControl` implementation provides a single header strip and selected-content presentation, without multirow or overflow header layout. These slices still need platform and native-interaction evidence. The checked-in control inventory documents the much larger Microsoft WPF surface; presence alone does not demonstrate behavioral parity.

The extended samples exercise Unicode insertion, selection, deletion and binding with unchanged application source. Portable text rendering uses bounded, grapheme-aware font fallback shared by measurement and drawing. Windows and macOS use native font matching. Linux checks known Noto CJK and emoji files first, then searches other installed fonts with Fontconfig. Fontconfig also discovers exact primary families. Explicit font paths and deterministic DejaVu/Liberation fallbacks work without Fontconfig. Missing installed coverage can still produce missing-glyph boxes. Successful input and binding tests do not establish glyph-rendering parity with native WPF.

## Reusable control libraries and replacements

Change the SDK to `ReactiveUI.RPF.Sdk` in both the application and available WPF control-library projects. Keep their XAML, code-behind, `UseWPF`, Windows target framework and project references. The SDK compiles portable XAML members and resource factories into the library; the application supplies the Skia renderer and Rust host. Control libraries therefore do not require native assets of their own.

Precompiled Microsoft WPF control assemblies reference Microsoft assembly identities and `WindowsBase`. The generated portable launcher enters an isolated assembly load context before constructing the application. In the foundation candidate, canonical WindowsBase contains the actual foundation definitions; the unsigned RPF.WindowsBase shim preserves old RPF-qualified routes. Earlier unchanged Microsoft-SDK-compiled dependency-property controls and genuine Microsoft-SDK BAML tests retain their original actor scope; they do not certify this migration or every Microsoft control. The BAML known-ID tables retain the upstream Microsoft MIT license and attribution.

The canonical Manipulations assembly follows the portable loader's app-local and resolver-mapped selection policy. The [17 October 2026 actual-loader validation](validation/manipulations-loader-2026-10-17/README.md) records 47 public host calls, a separate Default-context preload, and 100% coverage of the changed predicate's 3 executable lines and 16 branches. Its current actor and earlier package-consumer evidence are separate cohorts.

The four compatibility assemblies expose the WPF 10 assembly version and public-key identity so C# can compile direct references to existing binaries. They use .NET public signing with publicly available metadata, which provides no Microsoft private signature or Microsoft provenance. Package and file versions still come from MinVer. An existing library's Windows platform annotations remain visible to analyzers; rebuilding its source through RPF removes the Windows target assumption. Compatibility tests preserve the original library's declared platform contract while separately exercising its unchanged binary on the portable runtime.

Exact WPF delegate and event declarations, together with Key enum names, aliases and numeric values, are generated from `schema/wpf-events.json` by `tools/GenerateWpfEventApi.cs`. Handwritten event routing remains under strict analyzers. API generation preserves names and signatures without diagnostic suppressions.

Optional platform package replacements can be declared without changing application code:

```xml
<ItemGroup>
  <RPFWindowsPackageReference Include="Vendor.WindowsControls" Version="1.0.0" />
  <RPFPortablePackageReference Include="Vendor.PortableControls" Version="1.0.0" />
</ItemGroup>
```

Replace those example IDs with actual compatible packages. The SDK adds the selected items to `PackageReference` after choosing its backend and preserves their metadata, including `VersionOverride` for central package management. Matching package APIs are the developer's responsibility. Windows packages remain on the native Windows path; portable replacements must avoid Windows-only dependencies.

## Distribution size

The default portable application graph includes presentation, Skia rendering and the Rust window host. The separate Rust geometry library is opt-in through `<RPFIncludeNativeGeometry>true</RPFIncludeNativeGeometry>` or an explicit `RPF.Native` reference. Portable Release publishing omits native PDB symbols; retain them for native debugging with `<RPFIncludeNativeDebugSymbols>true</RPFIncludeNativeDebugSymbols>`. Managed application symbols remain available. Publish for one runtime identifier to avoid distributing every native architecture:

```text
dotnet publish validation/CompatibilityApp -c Release -r linux-x64 --self-contained false
```

Use `win-x64`, `win-arm64`, `linux-arm64`, `osx-x64` or `osx-arm64` for other targets. Windows publishes retain Microsoft WPF by default; add `-p:RPFBackend=Portable` to exercise RPF on Windows. Framework-dependent publishing requires a suitable .NET runtime on the target machine; self-contained publishing adds that runtime to the distribution.

No complete WPF parity or measured performance claim is asserted. Six native asset sets target Windows/Linux/macOS on x64/arm64. Hosted runtime tests validate runner architectures; packaging an asset does not prove every architecture executes correctly.

## Development

Keep existing UseWPF and Windows TFM for Visual Studio native tooling. Linux/macOS developers can use VS Code, Rider or another editor with dotnet build and dotnet run for application preview. Build once to generate XAML members; subsequent IDE design-time evaluations include those files for code completion. A portable visual designer, hot reload and Rider designer integration are not yet provided or verified.

`dotnet run tools/Build.cs -- verify` builds, tests, packages and checks package consumers. GitHub Actions runs Rust asset builds, SDK packaging and three OS verification. Smoke probes do not edit production fixture XAML or code-behind.
