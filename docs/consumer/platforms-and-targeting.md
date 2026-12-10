# Backends, operating systems and .NET targets

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Choose the backend and operating system

The **backend** chooses the UI implementation. The **TFM** chooses the managed API target. A **runtime identifier (RID)** chooses the OS and architecture for native assets and deployment. A Windows-looking source TFM can be normalized to `net10.0` by the portable SDK; it does not force a Windows deployment.

The current [SDK selection rules](../../src/RPF.Sdk/Sdk/Sdk.targets) are:

| Project/build situation | Automatic backend |
| --- | --- |
| Windows TFM, no RID, building on Windows | `WindowsWpf` |
| Windows TFM and `win-*` RID | `WindowsWpf` |
| Windows TFM and Linux/macOS RID | `Portable` |
| Windows TFM, no RID, building on Linux/macOS | `Portable` |
| Plain `net10.0` TFM | `Portable` |
| Windows host, Windows TFM, `UseWPF=true`, design-time build | `WindowsWpf`, including when Portable was requested |

Set `-p:RPFBackend=Portable` to use RPF on Windows or `-p:RPFBackend=WindowsWpf` to explicitly choose native WPF. Native WPF requires a Windows TFM and runs on Windows. Selecting it does not make it executable on Linux/macOS. Backend names are case-sensitive in the SDK validation.

Portable WPF builds define the `RPF_PORTABLE` C# compilation symbol after backend selection. Use it only for implementation that must call portable-specific extension APIs; keep ordinary WPF application and control code shared. Native `WindowsWpf` builds do not define the symbol, including design-time builds that deliberately use Microsoft's WPF designer.

The generated portable process entry point returns the code requested through `Application.Shutdown(exitCode)`, after mandatory provider and dispatcher cleanup. This matches native WPF process behavior and lets launchers, scripts and test runners distinguish a successful close from an application-reported failure.

| Deployment target | RID | Usual UI backend |
| --- | --- | --- |
| Windows x64 / Arm64 | `win-x64` / `win-arm64` | Microsoft WPF; Portable is optional |
| Linux x64 / Arm64 | `linux-x64` / `linux-arm64` | Portable |
| macOS Intel / Apple Silicon | `osx-x64` / `osx-arm64` | Portable |

**macOS limitation:** the Cocoa implementation is compiled only into `net10.0-macos` and `net11.0-macos` platform assets. A Windows TFM normalized to plain `net10.0` plus an `osx-*` RID does not select Cocoa and throws at startup on macOS. A macOS-targeted project, macOS workload and matching platform assets are necessary; an end-to-end packaged macOS application has not been verified here. See [PlatformBootstrap](../../src/RPF.Platform/PlatformBootstrap.cs).

These are desktop RID names, not a verified execution matrix. First-party runtime packages are managed; external engines and OS libraries still need compatible native dependencies. Runtime tests on hosted runners validate those runner architectures; asset packaging alone does not establish execution on every architecture. Publish for one RID per distribution and test that distribution on its target OS. Native compilation for another RID also requires its toolchain; passing a RID is not a universal cross-compiler.

Visual Studio on Windows retains the Microsoft WPF designer for Windows-targeted projects. Visual Studio 2026 was checked with the window and reusable UserControl fixtures. Open `samples/RPF.Samples.slnx` after packaging. Linux developers can build and run with VS Code, Rider or another editor. macOS requires the Cocoa assets and remains unverified as described above. Build once to generate XAML members for subsequent code completion. The repository supplies [Rider and VS Code portable preview plugins](designers-and-mobile.md). Their rendering covers the portable subset; preview updates are separate from application hot reload, which is not established here.

## Windows-only WPF boundaries

Most WPF application behavior remains a portable compatibility target. APIs whose contract is the Windows operating-system object itself are deliberately Windows-only and should stay behind a Windows backend boundary:

| Windows-only contract | Why it is not a literal portable-RPF target |
| --- | --- |
| `HwndHost`, `HwndSource`, `WindowInteropHelper`, Win32 message hooks and raw `HWND`/`MSG` integration | Linux and macOS do not expose Win32 window handles or the Windows message queue. Use an RPF provider or ordinary WPF controls in shared code, and isolate handle interop in a Windows-specific composition service. |
| `WindowsFormsHost`, WinForms and ActiveX hosting | The hosted technologies and their lifetime/input contracts are Windows components. |
| `D3DImage` Direct3D9 shared-surface interop | The surface, device-loss and synchronization contract is tied to Windows Direct3D. Portable rendering should use RPF image/media/viewport providers instead. |
| WPF `WebBrowser.Document`, COM-visible `ObjectForScripting`, MSHTML and ActiveX behavior | Portable WebBrowser uses a provider and cannot supply Windows COM identity. Navigation, rendering and portable scripting remain compatibility work; see the [browser boundary](../browser-backend.md#wpf-api-boundary). |

These exclusions do not make an entire application Windows-only. Prefer composition: keep view models, commands, XAML and portable controls shared, then inject the small Windows implementation only when `RPFBackend=WindowsWpf`. Do not replace a Windows identity with a portable object that merely has the same shape; fail with a specific diagnostic when Windows-only interop is requested on another operating system.

## Target frameworks and multiple TFMs

Runtime packages include `net10.0` and `net11.0` assets. `RPF.Reactive` additionally includes the matching Windows TFMs for Microsoft WPF applications. The XAML compiler and SDK build-time tools remain `net10.0`: the compiler host requirement and application runtime TFM are separate choices. .NET 11 uses the pinned release-candidate SDK until a stable release is adopted. The reactive dependency graph does not provide a .NET Standard target; these packages require .NET 10 or newer.

Precompiled third-party assemblies retain their original minimum .NET runtime. RPF supports .NET 10 and 11; rebuild available application source for a supported target. Binary fixture tests preserve their original .NET 10 assemblies and run on .NET 10 and 11.

For portable WPF compatibility, `UseWPF=true` remains the opt-in in the source project. The SDK records it, disables the Microsoft WPF compiler, strips the `-windows` suffix (including its OS version), clears Windows platform properties and removes Windows Desktop framework references. Thus `net10.0-windows` becomes an effective `net10.0` build when Portable is selected.

MSBuild `TargetFrameworks` is available, but **do not treat `net10.0;net10.0-windows` as two distinct portable builds**. Both normalize to `net10.0`; the default generated-XAML directory also uses that effective TFM. Avoid normalized duplicates and shared output directories. To select the managed target for each backend, use mutually exclusive conditions:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <UseWPF>true</UseWPF>
    <TargetFramework />
    <TargetFrameworks Condition="'$(RPFBackend)' != 'Portable'">net10.0-windows;net11.0-windows</TargetFrameworks>
    <TargetFrameworks Condition="'$(RPFBackend)' == 'Portable'">net10.0;net11.0</TargetFrameworks>
  </PropertyGroup>
</Project>
```

```text
dotnet build MyApp.csproj -c Release -p:RPFBackend=WindowsWpf
dotnet build MyApp.csproj -c Release -p:RPFBackend=Portable
```

For a Windows build and a portable build from a genuinely multi-targeted project, select one original TFM per command:

```xml
<PropertyGroup>
  <TargetFrameworks>net10.0;net10.0-windows</TargetFrameworks>
  <UseWPF>true</UseWPF>
</PropertyGroup>
```

```text
dotnet build MyApp.csproj -c Release -f net10.0-windows -p:RPFBackend=WindowsWpf
dotnet build MyApp.csproj -c Release -f net10.0 -p:RPFBackend=Portable
```

An unqualified all-TFM portable build can normalize both entries to the same target; use the explicit commands above. Do not run builds with the same effective TFM concurrently against shared `obj`/generated files. If your solution already sets `TargetFramework` in `Directory.Build.props`, remove or condition that single-TFM setting when introducing `TargetFrameworks`. Conditional source/items are evaluated during the SDK's normalization, so validate conditions that depend on the original Windows suffix. For six OS distributions of the same .NET 10 app, publish six RIDs rather than inventing six TFMs.
