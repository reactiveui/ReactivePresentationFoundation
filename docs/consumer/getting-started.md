# Get started and migrate WPF source

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## Get started

Use the latest .NET 11 SDK. The packaged XAML compiler runs on .NET 10, so install a .NET 10 runtime alongside the build SDK. The window, input, rendering, media and Viewport3D layers are managed code, so building and running them needs no Rust. The Servo provider is also managed; its separately deployed Servo engine remains native. Linux windows use Wayland; media playback needs the FFmpeg shared libraries and an audio server such as PulseAudio or PipeWire.

From this repository, build a local package set:

```text
dotnet run tools/Build.cs -- pack
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -c Release -f net10.0 -p:RPFBackend=Portable
```

First-party packages contain managed implementations; they require no first-party Rust adapter build or six-RID native payload collection. The separately licensed Servo engine and its dependencies remain external deployment inputs. Packing writes packages to `artifacts/packages`, sets the actual SDK package version in the sample project declarations, and generates the sample package-version props. [samples/NuGet.Config](../../samples/NuGet.Config) resolves that feed and nuget.org using an isolated verification cache.

On Windows or macOS, platform packages include macOS targets by default and
need the matching .NET macOS workloads. If those workloads are unavailable and
you need a Windows or Linux verification cohort, set the environment variable
`RPFWithoutAppleTargets=true` for the build process before running the pack
command. The resulting platform package does not contain the macOS assets and
cannot verify or deploy the macOS backend. Leave the variable unset when
building the complete package cohort.

### Fedora development host

Install the pinned SDK, the .NET 10 and 11 runtimes for the sample verification matrix, with no Rust toolchain required for the managed package build. On Fedora 45, install the compositor, font, media and GPU prerequisites with:

```sh
sudo dnf install -y weston libxkbcommon fontconfig freetype \
  dejavu-sans-fonts dejavu-serif-fonts google-noto-sans-cjk-fonts \
  google-noto-color-emoji-fonts mesa-vulkan-drivers vulkan-loader \
  ffmpeg-free pulseaudio-libs
```

The Linux open/save dialogs additionally require the GTK 3 runtime (`sudo dnf install gtk3`). See [file dialogs](../file-dialogs.md) for supported behavior and native validation.

The portable renderer recognizes Fedora's DejaVu, Liberation, Noto CJK and Noto COLRv1 font locations. No Debian font-directory symlinks are required. Explicit `RPF_FONT_PATH`, `RPF_FONT_BOLD_PATH`, `RPF_FONT_ITALIC_PATH` and `RPF_FONT_BOLD_ITALIC_PATH` settings still override the primary font files.

From the repository root, create the local feed directory before restoring, then build the packages using the commands above:

```sh
mkdir -p artifacts/packages
dotnet restore RPF.slnx
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers -nr:false --no-restore
dotnet run tools/RunUnderWeston.cs -- dotnet run tools/Build.cs -- smoke
dotnet run --project samples/OperationsDashboard/OperationsDashboard.App -c Release -f net10.0 -p:RPFBackend=Portable
```

The smoke command publishes and exercises the SDK-switch fixture, reusable-control application, gallery, task board and dashboard on .NET 10 and 11. `tools/RunUnderWeston.cs` starts a private headless Weston compositor for the command; when supported, it requests Weston's fake seat so clipboard-dependent checks have an input serial. Older Weston versions without that option can still run the compositor, but clipboard-dependent smoke checks need a compositor with a seat. This does not verify physical display hardware. Media and Viewport3D are managed and need no extra build step; see [Viewport3D](../native-viewport.md) and [media](../native-media.md) for the FFmpeg and audio requirements.

For persistent machine-local sample settings, `samples/Directory.Build.props` imports an optional, Git-ignored `samples/RPF.LocalDevelopment.props`. It can select `RuntimeIdentifier=linux-x64` and, for the Servo engine, `RPFOptionalNativeAssetsRoot` and `RPFOptionalNativeNoticesRoot` for local portable runs. Keep these settings conditional on Linux and the portable backend; exclude `RPFVerificationBackend` runs so the smoke matrix retains its isolated output paths. Local settings survive rebuilding the generated package-version props and should not be committed or treated as portable distribution packages.

For an application outside this repository:

1. Obtain a complete RPF package set or build local packages above.
2. Add its directory to your application's `NuGet.Config`. Keep nuget.org available for dependencies.
3. Resolve `ReactiveUI.RPF.Sdk` at the **actual version in your package set** with `Project Sdk="ReactiveUI.RPF.Sdk/ACTUAL_PACKAGE_VERSION"`.
4. Restore and build using a suitable SDK for the application's TFM, with the .NET 10 compiler runtime installed. Do not copy the literal version placeholder below.

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="RPFLocal" value="D:/packages/rpf" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

```json
{
  "sdk": { "version": "11.0.100-rc.3.26522.148", "rollForward": "latestPatch", "allowPrerelease": true },
  "msbuild-sdks": { "ReactiveUI.RPF.Sdk": "ACTUAL_PACKAGE_VERSION" }
}
```

MinVer derives the package version from full Git history and `v`-prefixed tags, with a `0.1` minimum and `preview.0` prerelease identifiers. The SDK embeds the same version in its RPF runtime references. Use matching SDK and runtime packages; a development checkout does not imply a fixed published version.

## Migrate an application or control library

With SDK resolution configured, replace `Microsoft.NET.Sdk` with `ReactiveUI.RPF.Sdk`. Preserve the existing XAML, code-behind, `UseWPF`, target framework and project references for the first migration check:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

[WpfSdkSwitch](../../validation/COHORTS.md) includes a `.csproj.before` file recording this SDK-only change. Windows uses the original WPF implementation; the portable compiler generates `InitializeComponent`, named fields, resource factories and application startup from supported source XAML.

For a reusable library, change its SDK too, retain `UseWPF=true`, and use `OutputType=Library` or omit `OutputType`. [CompatibilityControls](../../samples/CompatibilityControls) demonstrates a separately compiled UserControl and theme dictionary referenced by [CompatibilityApp](../../validation/COHORTS.md). The SDK adds the portable presentation and reactive packages to libraries; applications additionally receive rendering, window hosting and binary compatibility packages. A control library does not need its own native window assets.

Inventory Windows-specific packages, interop and unsupported controls before portable deployment. An SDK swap cannot translate arbitrary Windows dependencies. Prefer rebuilding available library source through RPF. For precompiled WPF assemblies, the portable launcher uses an isolated assembly load context and presentation identity replacements. The [foundation candidate](../foundation-ownership.md) places real foundation types in canonical WindowsBase, preserves old RPF.WindowsBase routes through an unsigned shim, and makes Facade dependency-only; strict four-TFM builds and the fresh eight-package compile/reference/deps/publish graph pass. All 16 package runtimes, the unchanged 80-check legacy caller and all 16 SDK evaluations pass; actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. The complete 22-package native release, Windows execution and full WPF parity remain pending. The BAML loader handles supported existing compiled resources and component connections. Earlier unchanged dependency-property control and genuine BAML fixtures retain their dated scope; arbitrary third-party assemblies and the complete BAML protocol are not covered. See [binary compatibility and assembly identity details](../architecture-and-compatibility.md#reusable-control-libraries-and-replacements).
