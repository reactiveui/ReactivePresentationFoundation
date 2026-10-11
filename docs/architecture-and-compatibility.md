# RPF architecture and compatibility

RPF is an independently authored development preview. Application XAML and C# keep familiar `System.Windows` namespaces. Portable source compatibility currently covers a small WPF subset. Arbitrary precompiled WPF control assemblies are not binary compatible with this runtime.

## SDK selection

`RPF.Sdk` preserves Microsoft's WPF runtime and markup compiler for Windows builds. This also preserves prerequisites for the Visual Studio WPF designer; actual designer integration depends on the installed IDE and project environment.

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

Public WPF-shaped types retain necessary API inheritance. Internal stores and platform services use composition. All first-party native code is Rust; Skia and HarfBuzz remain external dependencies.

## Portable limits

The fixture uses App.xaml, x:Class, StartupUri, Grid, Border, StackPanel, TextBlock, Button, control templates, routed click and INPC binding. Wider property precedence, resources, pack URIs, third-party controls, documents, printing, media, 3D, effects, keyboard/IME, accessibility, modal windows and Windows interop need further implementation.

No complete WPF parity or measured performance claim is asserted. Six native asset sets target Windows/Linux/macOS on x64/arm64. Hosted runtime tests validate runner architectures; packaging an asset does not prove every architecture executes correctly.

## Development

Keep existing UseWPF and Windows TFM for Visual Studio native tooling. Linux/macOS developers can use VS Code, Rider or another editor with dotnet build and dotnet run for application preview. Build once to generate XAML members; subsequent IDE design-time evaluations include those files for code completion. A portable visual designer, hot reload and Rider designer integration are not yet provided or verified.

`dotnet run tools/Build.cs -- verify` builds, tests, packages and checks package consumers. GitHub Actions runs Rust asset builds, SDK packaging and three OS verification. Smoke probes do not edit production fixture XAML or code-behind.
