# Reactive Presentation Foundation (RPF)

**Build once. Run everywhere. Reactively.**

### The future of XAML is reactive.

RPF is a cross-platform reactive UI framework inspired by WPF. Its goal is to run existing WPF application source on Windows, Linux and macOS by changing the project SDK.

**Development preview:** Windows builds retain Microsoft WPF for compatibility. Portable builds use an independently authored C# runtime and XAML compiler, ReactiveUI.Primitives, SkiaSharp 4 and a Rust window bridge. Portable compatibility is incomplete; see the [compatibility notes](docs/architecture-and-compatibility.md).

## Swap the SDK

```xml
<Project Sdk="RPF.Sdk/0.1.0-preview.7">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

The [WPF sample](samples/WpfSdkSwitch) keeps its existing XAML and code-behind. Its [original project](samples/WpfSdkSwitch/WpfSdkSwitch.csproj.before) records the SDK change. Unsupported portable features produce diagnostics; arbitrary Windows dependencies cannot be made cross-platform by an SDK alone.

Preview packages are built locally and have not been published to NuGet. Samples use the `artifacts/packages` feed; external consumers need a feed containing the RPF packages.

## Build and run

Requirements: .NET SDK 10.0.401 or compatible patch and Rust stable. Windows MSVC targets need the Visual Studio linker and Windows SDK. Linux window builds need X11/Wayland development libraries.

```text
dotnet run tools/Build.cs -- native
dotnet run tools/Build.cs -- pack --require-all-native
dotnet run tools/Build.cs -- verify --skip-native --skip-pack
dotnet run --project samples/WpfSdkSwitch -c Release
```

Local packaging with only current-machine assets uses `--allow-partial-native`. Complete packages require six Windows/Linux/macOS x64/arm64 asset sets. Use `-p:RPFBackend=Portable` to test the portable runtime on Windows.

GitHub Actions builds native assets, packages the SDK, and runs TUnit tests and the unchanged WPF fixture on Windows, Linux and macOS. Test-only probes check layout, rendered pixels and a routed click updating a binding. This validates the fixture, not universal WPF parity.

## Reactive core and tooling

Properties and events expose ReactiveUI.Primitives streams in the C# core. Rendering and platform services use composition. Imports and aliases are MSBuild `<Using>` items.

Visual Studio uses the native Windows WPF design-time path. VS Code and Rider on Linux/macOS can build the same XAML and C# and run the application for preview. A cross-platform visual designer is not yet supplied.

All repository-authored native code is Rust. SkiaSharp and HarfBuzz are external native dependencies. See [rendering notes](docs/rendering-options.md) for limits.
