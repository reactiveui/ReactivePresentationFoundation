# RPF architecture and compatibility

RPF is an independently authored development preview. Application XAML and C# keep familiar `System.Windows` namespaces. Portable source compatibility currently covers a small WPF subset. Arbitrary precompiled WPF control assemblies are not binary compatible with this runtime.

## SDK selection

`RPF.Sdk` preserves Microsoft's WPF runtime and markup compiler for Windows builds. Visual Studio 2026 was checked with the SDK-swapped window sample and the reusable UserControl library: both rendered in the XAML designer without reported XAML issues. The SDK detects the Windows host even when Visual Studio leaves MSBuild's `OS` property empty. Installed desktop tooling and a restored SDK remain prerequisites.

Linux and macOS select the portable C# runtime, independently authored XML XAML compiler, SkiaSharp 4 renderer and Rust window host. `-p:RPFBackend=Portable` exercises this path on Windows. `RPFBackend=WindowsWpf` explicitly selects native Windows WPF.

The portable compiler generates InitializeComponent, named fields and application startup. Unsupported XAML reports file and line diagnostics. It does not load or compile BAML. Missing APIs cause compilation errors; Windows-specific external interop still needs developer review.

The blanket portable compatibility notice is informational. Actual unsupported features retain warnings or errors. Portable startup activates `Application.Current` after application construction and before `InitializeComponent`; it is unavailable inside the application constructor. Custom entry points should call `RPF.Presentation.PresentationRuntime.ActivateApplication(app)` before initialization. `Run` also activates an application for manual startup. Native Windows WPF constructor behavior is unchanged.

MinVer derives package versions from `v`-prefixed Git tags and commit height, with a `0.1` minimum and `preview.0` prerelease identifiers. The SDK's packaged version is baked into its runtime dependency references. Build tooling generates sample SDK resolution and package versions from the actual SDK package, avoiding mismatched development versions.

## Composition

| Component | Responsibility |
| --- | --- |
| RPF.Core | Reactive property storage using ReactiveUI.Primitives |
| RPF.WindowsBase | Dependency properties, geometry and dispatcher |
| RPF.PresentationCore | Visuals, drawing contracts and input/events |
| RPF.PresentationFramework | Application, window, layout, templates and binding |
| RPF.Wpf.Skia | CPU rendering, text measurement and hit testing |
| RPF.Platform.Rust | Managed lifecycle, dispatcher pumping and frame submission |
| Rust crates | Fixed-width native geometry and window/pixel ABI |

Public WPF-shaped types retain necessary API inheritance. Internal stores and platform services use composition. All first-party native code is Rust; Skia remains an external dependency.

## Portable limits

The original fixture uses App.xaml, x:Class, StartupUri, Grid, Border, StackPanel, TextBlock, Button, control templates, routed click and INPC binding. The compatibility fixture adds a separately compiled UserControl library, merged resource dictionaries, component resource URIs, explicit and implicit styles, setters, TemplateBinding, DataTemplate, ContentControl, Label, ItemsControl and CheckBox. Resource lookup searches element ancestors and application resources. Dynamic resource replacements and effective dependency-property changes remain observable through the reactive core. Local property values take precedence over style setters.

These features cover a defined subset. Style triggers, animations, full dependency-property precedence, arbitrary markup extensions, BAML, documents, printing, media, 3D, effects, keyboard/IME, accessibility, modal windows and Windows interop need further implementation. ItemsControl displays items without selection or virtualization. CheckBox supports pointer activation and checked-state changes; keyboard input remains unsupported.

## Reusable control libraries and replacements

Change the SDK to `RPF.Sdk` in both the application and available WPF control-library projects. Keep their XAML, code-behind, `UseWPF`, Windows target framework and project references. The SDK compiles portable XAML members and resource factories into the library; the application supplies the Skia renderer and Rust host. Control libraries therefore do not require native assets of their own.

Precompiled Microsoft WPF control assemblies reference signed Microsoft assembly identities and `WindowsBase`. The portable runtime uses independently authored assemblies with different identities, including `RPF.WindowsBase`. A matching namespace does not make those binaries compatible. Rebuild available source through RPF, or provide a portable replacement exposing the required API.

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
dotnet publish samples/CompatibilityApp -c Release -r linux-x64 --self-contained false
```

Use `win-x64`, `win-arm64`, `linux-arm64`, `osx-x64` or `osx-arm64` for other targets. Windows publishes retain Microsoft WPF by default; add `-p:RPFBackend=Portable` to exercise RPF on Windows. Framework-dependent publishing requires a suitable .NET runtime on the target machine; self-contained publishing adds that runtime to the distribution.

No complete WPF parity or measured performance claim is asserted. Six native asset sets target Windows/Linux/macOS on x64/arm64. Hosted runtime tests validate runner architectures; packaging an asset does not prove every architecture executes correctly.

## Development

Keep existing UseWPF and Windows TFM for Visual Studio native tooling. Linux/macOS developers can use VS Code, Rider or another editor with dotnet build and dotnet run for application preview. Build once to generate XAML members; subsequent IDE design-time evaluations include those files for code completion. A portable visual designer, hot reload and Rider designer integration are not yet provided or verified.

`dotnet run tools/Build.cs -- verify` builds, tests, packages and checks package consumers. GitHub Actions runs Rust asset builds, SDK packaging and three OS verification. Smoke probes do not edit production fixture XAML or code-behind.
