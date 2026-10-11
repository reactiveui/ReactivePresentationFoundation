# Reactive Presentation Foundation (RPF)

**Build once. Run everywhere. Reactively.**

### The future of XAML is reactive.

RPF is a cross-platform reactive UI framework inspired by WPF. Its goal is to run existing WPF application source on Windows, Linux and macOS by changing the project SDK.

**Development preview:** Windows builds retain Microsoft WPF for compatibility. Portable builds use an independently authored C# runtime and XAML compiler, ReactiveUI.Primitives, SkiaSharp 4 and a Rust window bridge. Portable compatibility is incomplete; see the [compatibility notes](docs/architecture-and-compatibility.md).

## Swap the SDK

```xml
<Project Sdk="RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

The [WPF sample](samples/WpfSdkSwitch) keeps its existing XAML and code-behind. Its [original project](samples/WpfSdkSwitch/WpfSdkSwitch.csproj.before) records the SDK change. Unsupported portable features produce diagnostics; arbitrary Windows dependencies cannot be made cross-platform by an SDK alone.

Preview packages are built locally and have not been published to NuGet. Samples use the `artifacts/packages` feed; external consumers need a feed containing the RPF packages.

The samples resolve the SDK version through a generated `global.json`. External applications can specify `RPF.Sdk/<package-version>` in the SDK declaration. MinVer computes package versions from Git history using `v`-prefixed tags, a `0.1` minimum version and `preview.0` prerelease identifiers. CI fetches full history and tags. All RPF packages and the SDK's runtime references share that version.

MinVer, StyleSharp, PerformanceSharp, SecuritySharp and Roslynator are private development dependencies for the RPF solution and its C# tools. Existing application samples remain independent consumers with unchanged source, rather than inheriting RPF's repository coding-style rules.

## Build and run

Requirements: .NET SDK 10.0.401 or compatible patch and Rust stable. Windows MSVC targets need the Visual Studio linker and Windows SDK. Linux window builds need X11/Wayland development libraries.

```text
dotnet run tools/Build.cs -- native
dotnet run tools/Build.cs -- pack --require-all-native
dotnet run tools/Build.cs -- verify --skip-native --skip-pack
dotnet run --project samples/WpfSdkSwitch -c Release
```

Local packaging with only current-machine assets uses `--allow-partial-native`. Complete packages require six Windows/Linux/macOS x64/arm64 asset sets. Use `-p:RPFBackend=Portable` to test the portable runtime on Windows.

GitHub Actions builds native assets, packages the SDK, and runs TUnit tests and unchanged WPF application/control-library fixtures on Windows, Linux and macOS. Test-only probes check layout, rendered pixels, resources, styles, templates, item bindings, checkbox events and dynamic updates. The compatibility application is published for each runner's runtime identifier. These checks validate the fixtures, not universal WPF parity.

The [control gallery](samples/ControlGallery) combines the implemented controls with Unicode editing, two-way bindings, focus styles and named template triggers. The [task board](samples/TaskBoard) exercises nested observable collections, reusable UserControls, converter resources, merged themes and dynamic filtering. Their original project files record the SDK-only change, and the smoke command checks both applications on each platform.

Release builds use the [Certum signing workflow](docs/releasing.md). The manually dispatched release pipeline requires successful cross-platform tests before signing RPF's Windows binaries and NuGet packages, verifying the configured certificate and uploading the verified package set as GitHub Actions artifacts. NuGet publication and tagged GitHub releases are independent opt-ins, both disabled by default.

## Reactive core and tooling

Properties and events expose ReactiveUI.Primitives streams in the C# core. Rendering and platform services use composition. Imports and aliases are MSBuild `<Using>` items.

Open `samples/RPF.Samples.slnx` after packaging to resolve the sample SDK version from `samples/global.json`. Visual Studio uses the native Windows WPF design-time path. VS Code and Rider on Linux/macOS can build the same XAML and C# and run the application for preview. A cross-platform visual designer is not yet supplied.

All repository-authored native code is Rust. SkiaSharp supplies external native rendering dependencies. See [rendering notes](docs/rendering-options.md) for limits.
