# Reactive Presentation Foundation (RPF)

**Build once. Run everywhere. Reactively.**

### The future of XAML is reactive.

RPF is a modern, cross-platform, reactive UI framework inspired by WPF. It brings the familiar Presentation Foundation programming model into a new era — reactive, high-performance, and designed to run on Windows, Linux, and macOS.

Built on ReactiveUI.Primitives for developers who love XAML, data binding, and declarative UI, RPF preserves the spirit of WPF while removing its platform limitations.

**Development preview:** that is the product direction. The current implementation verifies a small existing WPF application on Windows x64 using source-built portable WPF assemblies, the WPF XAML/BAML compiler, SkiaSharp 4 and a Rust window host. Linux/macOS execution and broad application compatibility remain unverified. See the [compatibility matrix](docs/architecture-and-compatibility.md).

## Swap the SDK

The included [WPF fixture](samples/WpfSdkSwitch/WpfSdkSwitch.csproj) changes only the SDK declaration from its [original project](samples/WpfSdkSwitch/WpfSdkSwitch.csproj.before):

```xml
<Project Sdk="RPF.Sdk/0.1.0-preview.5">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

Its ordinary WPF `App.xaml`, `StartupUri`, `x:Class`, layout, template, button event and `INotifyPropertyChanged` binding run through the portable transport. Application code continues to use `System.Windows`; RPF startup is supplied by the SDK. The Windows-shaped TFM preserves the initial API contract and is not evidence that every Windows API can run elsewhere.

The preview packages are built locally, not published to NuGet. `samples/NuGet.Config` includes the local feed. An external consumer must configure a feed containing the same packages. Precompiled WPF control packages require separate compatibility checks.

## Implementation

| Component | Responsibility |
| --- | --- |
| `RPF.Core` | Typed, validated, thread-affine property storage with synchronous ReactiveUI.Primitives change signals; an optional composition primitive alongside WPF dependency properties |
| `RPF.Rendering` / `RPF.Rendering.Skia` | Backend-neutral headless frame contract and SkiaSharp 4.153.1 CPU rendering to PNG |
| `RPF.Wpf.Skia` | Actual WPF visual/drawing traversal, geometry operations and bounded Skia/HarfBuzz text formatting |
| `RPF.Platform.Rust` | Managed WPF startup, portable presentation sources, dispatcher pumping, input routing and Skia frame presentation |
| Rust native crates | Window lifecycle, pixel presentation and ordered pointer events; separate geometry ABI foundation |
| `RPF.Sdk` | Portable managed assemblies, theme assemblies, XAML/BAML build tasks, runtime references and automatic startup |

Core code is C# wherever practical. All first-party native code is Rust. SkiaSharp and HarfBuzz are external native dependencies, including C/C++ source. Global imports and aliases are MSBuild `<Using>` items. The [rendering notes](docs/rendering-options.md) explain current scope.

## Build and verify

Requirements: .NET SDK 10.0.401 or compatible patch, Git, Perl and Rust stable. On Windows, Rust's MSVC target needs Visual Studio linker libraries and the Windows SDK; RustRover alone does not supply them. This machine uses Rust's working GNU toolchain without an administrator installation.

From PowerShell 7:

```powershell
# First build: clones pinned LibreWPF and recursive submodules,
# applies the recorded managed patch, and builds the portable transport.
./scripts/build-transport.ps1

# Builds both Rust libraries, solution, TUnit tests, packages and samples.
./scripts/verify.ps1 -RustToolchain stable-x86_64-pc-windows-gnu

# Launch the packaged WPF fixture after verification.
dotnet run --project samples/WpfSdkSwitch -c Release --no-build
```

An existing pinned checkout can be supplied with `-SourcePath`. Build artifacts are under `artifacts/transport`; its manifest records the source revision and patch hash. Use Mtpunittestmcp to inspect generated Cobertura reports. Contract tests and pixel checks do not establish complete WPF parity.

The headless SDK sample is also available:

```powershell
dotnet run --project samples/ReactiveFrame -c Release -- artifacts/reactive-frame.png
```

Samples are excluded from the solution because their packaged SDK must be built first. SkiaSharp is selected automatically for WPF projects; headless projects can set `<RPFRenderingBackend>SkiaSharp</RPFRenderingBackend>`. Unsupported backend values and WinForms integration produce explicit SDK diagnostics.

## Source lineage

RPF builds a pinned [LibreWPF](https://github.com/wieslawsoltes/LibreWPF/tree/e8856cb71d4e348a52dafa8a565e19324df85418) managed WPF transport and markup compiler, with the small [portable patch](managed/portable-transport.patch). The SDK carries source provenance and upstream license notices. It uses the full managed WPF source, rather than similarly named compatibility shims in ProGPU. No upstream native MIL renderer is shipped.

Windows-only integration, printing, advanced media/3D/effects, multilingual editing, complete keyboard/IME/accessibility and production-grade multi-window behavior require further work. The [architecture and compatibility document](docs/architecture-and-compatibility.md) separates implemented behavior from the roadmap.
