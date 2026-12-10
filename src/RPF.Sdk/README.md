# ReactiveUI.RPF.Sdk

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

MSBuild SDK for sharing WPF-style XAML and C# between Microsoft WPF on Windows and the RPF portable desktop runtime. RPF is a preview with incomplete WPF compatibility.

RPF is a development preview. Packages are not yet published to a public NuGet feed; obtain the matching package set from a release artifact or build a local feed. Keep all RPF package versions aligned.

## Use

Resolve `ReactiveUI.RPF.Sdk` at the exact version supplied by your release artifact or local feed using `msbuild-sdks` in `global.json`, then change the project to `<Project Sdk="ReactiveUI.RPF.Sdk">`. Keep `<UseWPF>true</UseWPF>`, existing XAML and code-behind. A control library uses the same SDK; the application supplies the renderer and window host.

Configure SDK resolution as described in the consumer guide; do not add the SDK as an ordinary runtime PackageReference.

Linux D-Bus is an optional managed transport. Set `RPFBackend=Portable` and `RPFEnableLinuxDbus=true` to reference `RPF.Linux.DBus` at the matching RPF version. The default is off; opting in opens no connection. Package selection supports ridless and Linux cross-published builds independently of the build host. The APIs require Linux at runtime. The native `WindowsWpf` backend rejects this option with `RPF0007`.

Linux accessibility is an optional managed package. Set `RPFBackend=Portable` and `RPFEnableLinuxAtSpi=true` to reference `RPF.Linux.AtSpi` at the matching RPF version, which brings in `RPF.Accessibility` and `RPF.Linux.DBus`. The default is off and opting in starts nothing: call `AtSpiBridgeWatcher.WatchAsync` or `AtSpiBridge.StartAsync` from the application. See [Linux accessibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/linux-atspi.md). The native `WindowsWpf` backend rejects this option with `RPF0010`.

Portable `UseWPF=true` projects select `RPF.WindowsBase.Canonical` and dependency-only `RPF.WindowsBase.Facade` in both ordinary `Version` and central `VersionOverride` modes. Source substitution selects the implementation and legacy-shim projects. WindowsWpf receives neither portable foundation package. All 16 source/installed SDK evaluations pass; this evaluation matrix does not establish a complete native release or all application profiles. See the foundation migration guide for actual main build/759-test results, completed bounded context binding and mechanical archive checks; fresh archive review V2901 and scoped managed acceptance pass.

## Requirements and limits

Windows defaults to Microsoft WPF and its desktop tooling. `RPFBackend=Portable` selects portable execution on Windows; `RPFBackend=WindowsWpf` selects native WPF explicitly. Portable builds use the bundled .NET 10 compiler host and a defined compatibility subset. Publish for the target OS and validate external controls and native dependencies. macOS requires the macOS-targeted Cocoa assets and workload; a Windows TFM normalized to plain .NET plus an osx RID is insufficient, and the packaged macOS route remains unverified.

## Consumer documentation

- [Getting started and package acquisition](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/README.md)
- [Architecture, backend selection and compatibility](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Component guidance](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/architecture-and-compatibility.md)
- [Linux D-Bus transport and sample](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/linux-dbus.md)

The package includes the repository MIT LICENSE and the RPF product icon. External runtime dependencies retain their own licenses and deployment requirements.
