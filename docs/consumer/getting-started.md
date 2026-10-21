# Get started and migrate WPF source

[Consumer documentation](../../README.md) · [Guide index](README.md)

## Get started

Use the .NET SDK selected by [global.json](../../global.json): **11.0.100-rc.2.26504.105**, rolling forward to compatible installed patches with prereleases enabled. The packaged XAML compiler runs on .NET 10, so install a .NET 10 runtime alongside the build SDK. Rust stable is required to build the repository's native assets; consumers of complete packages do not need Rust. Windows MSVC native builds need the Visual Studio C++ linker and Windows SDK. Linux native window builds need X11/Wayland development libraries.

From this repository, build host native assets and a local package set:

```text
dotnet run tools/Build.cs -- native
dotnet run tools/BuildServoAdapter.cs
dotnet run tools/Build.cs -- pack --allow-partial-native
dotnet run --project samples/WpfSdkSwitch -c Release
```

Partial packages are for local development on the available architectures and require at least one current-source core/window pair and Servo adapter. Complete distribution packages require all twelve core/window libraries and all six Servo adapters. The separately licensed Servo engine remains an external deployment choice. Packing writes packages to `artifacts/packages`, generates `samples/global.json` with the actual SDK package version, and generates the sample package-version props. [samples/NuGet.Config](../../samples/NuGet.Config) resolves that feed and nuget.org using an isolated verification cache.

### Fedora development host

Install the pinned SDK, the .NET 8–10 runtimes for the sample verification matrix, and Rust stable. On Fedora 45, install the native build, virtual-display and font prerequisites with:

```sh
sudo dnf install -y gcc gcc-c++ make cmake pkgconf-pkg-config \
  libX11-devel wayland-devel libxkbcommon-devel libXtst-devel \
  openssl-devel fontconfig-devel freetype-devel \
  xorg-x11-server-Xvfb xorg-x11-xauth xdotool \
  dejavu-sans-fonts dejavu-serif-fonts google-noto-sans-cjk-fonts \
  google-noto-color-emoji-fonts mesa-vulkan-drivers vulkan-loader
```

The Linux open/save dialogs additionally require the GTK 3 runtime (`sudo dnf install gtk3`). See [file dialogs](../file-dialogs.md) for supported behavior and native validation.

The portable renderer recognizes Fedora's DejaVu, Liberation, Noto CJK and Noto COLRv1 font locations. No Debian font-directory symlinks are required. Explicit `RPF_FONT_PATH`, `RPF_FONT_BOLD_PATH`, `RPF_FONT_ITALIC_PATH` and `RPF_FONT_BOLD_ITALIC_PATH` settings still override the primary font files.

From the repository root, create the local feed directory before restoring, then build native assets and packages using the commands above:

```sh
mkdir -p artifacts/packages
dotnet restore RPF.slnx
dotnet build RPF.slnx -c Release -m:2 --disable-build-servers -nr:false --no-restore
env -u WAYLAND_DISPLAY xvfb-run -a dotnet run tools/Build.cs -- smoke
dotnet run --project samples/TaskBoard -c Release -p:RPFBackend=Portable
```

The smoke command publishes and exercises the SDK-switch fixture, reusable-control application, gallery, task board and dashboard on .NET 8–11. Xvfb supplies X11; it does not verify native Wayland or physical display hardware. Optional Viewport3D and media engines require separate builds and deployment inputs described in [native viewport](../native-viewport.md) and [native media](../native-media.md). Media compilation additionally needs `ffmpeg-free-devel`, `alsa-lib-devel` and `clang-devel` on Fedora.

For persistent machine-local sample settings, `samples/Directory.Build.props` imports an optional, Git-ignored `samples/RPF.LocalDevelopment.props`. After building the optional engines, that file can select `RuntimeIdentifier=linux-x64`, `RPFOptionalNativeAssetsRoot` and `RPFOptionalNativeNoticesRoot` for local portable runs. The asset root must contain `linux-x64/librpf_media.so` and `linux-x64/librpf_viewport_native.so`, with real dependency notices and local build provenance in the notices root. Keep these settings conditional on Linux and the portable backend; exclude `RPFVerificationBackend` runs so the smoke matrix retains its isolated output paths. Local settings survive rebuilding the generated package-version props and should not be committed or treated as portable distribution packages.

For an application outside this repository:

1. Obtain a complete RPF package set or build local packages above.
2. Add its directory to your application's `NuGet.Config`. Keep nuget.org available for dependencies.
3. Resolve `RPF.Sdk` at the **actual version in your package set**, either with `Project Sdk="RPF.Sdk/ACTUAL_PACKAGE_VERSION"` or a `global.json` `msbuild-sdks` entry.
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
  "sdk": { "version": "11.0.100-rc.2.26504.105", "rollForward": "latestPatch", "allowPrerelease": true },
  "msbuild-sdks": { "RPF.Sdk": "ACTUAL_PACKAGE_VERSION" }
}
```

MinVer derives the package version from full Git history and `v`-prefixed tags, with a `0.1` minimum and `preview.0` prerelease identifiers. The SDK embeds the same version in its RPF runtime references. Use matching SDK and runtime packages; a development checkout does not imply a fixed published version.

## Migrate an application or control library

With SDK resolution configured, replace `Microsoft.NET.Sdk` with `RPF.Sdk`. Preserve the existing XAML, code-behind, `UseWPF`, target framework and project references for the first migration check:

```xml
<Project Sdk="RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

[WpfSdkSwitch](../../samples/WpfSdkSwitch), [ControlGallery](../../samples/ControlGallery) and [TaskBoard](../../samples/TaskBoard) include `.csproj.before` files recording this SDK-only change. Windows uses the original WPF implementation; the portable compiler generates `InitializeComponent`, named fields, resource factories and application startup from supported source XAML.

For a reusable library, change its SDK too, retain `UseWPF=true`, and use `OutputType=Library` or omit `OutputType`. [CompatibilityControls](../../samples/CompatibilityControls) demonstrates a separately compiled UserControl and theme dictionary referenced by [CompatibilityApp](../../samples/CompatibilityApp). The SDK adds the portable presentation and reactive packages to libraries; applications additionally receive rendering, window hosting and binary compatibility packages. A control library does not need its own native window assets.

Inventory Windows-specific packages, interop and unsupported controls before portable deployment. An SDK swap cannot translate arbitrary Windows dependencies. Prefer rebuilding available library source through RPF. For precompiled WPF assemblies, the portable launcher uses an isolated assembly load context and presentation identity replacements. The [foundation candidate](../foundation-ownership.md) places real foundation types in canonical WindowsBase, preserves old RPF.WindowsBase routes through an unsigned shim, and makes Facade dependency-only; strict four-TFM builds and the fresh eight-package compile/reference/deps/publish graph pass. All 16 package runtimes, the unchanged 80-check legacy caller and all 16 SDK evaluations pass; actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. The complete 22-package native release, Windows execution and full WPF parity remain pending. The BAML loader handles supported existing compiled resources and component connections. Earlier unchanged dependency-property control and genuine BAML fixtures retain their dated scope; arbitrary third-party assemblies and the complete BAML protocol are not covered. See [binary compatibility and assembly identity details](../architecture-and-compatibility.md#reusable-control-libraries-and-replacements).


