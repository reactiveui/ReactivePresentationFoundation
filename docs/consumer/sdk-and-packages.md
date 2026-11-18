# SDK options and package selection

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [API and examples](api-and-examples.md)

## SDK options and package replacements

The [foundation migration guide](../foundation-ownership.md) describes the 22-package source contract installed in the main working tree. `RPF.WindowsBase.Canonical` supplies WindowsBase.dll; existing `RPF.WindowsBase` supplies the unsigned legacy shim; `RPF.WindowsBase.Facade` carries dependencies and four `_._` assets with no DLL. Portable SDK references add canonical and Facade in both ordinary and central-version modes. Source substitution uses the implementation and legacy-shim projects. WindowsWpf receives neither portable foundation package. The separately pinned producer passes strict foundation/Compatibility builds for all four TFMs; feed `0.0.0-preview.2669` passes its exact eight-ID graph and 20 compile cases (16 positive build/reference/deps/publish inventories plus four expected canonical-only PF negatives). All 16 package runtimes, the packaged 80-check legacy caller and 16 source/installed SDK evaluations pass in the [dossier](../validation/foundation-ownership-2026-10-18/README.md); historical 21-package results below retain their original scope. Actual main net10.0 WindowsBase build, 759/759 tests, bounded source/output context binding and mechanical source-only archive checks pass. Fresh independent archive review V2901 and scoped managed acceptance pass. This eight-package feed is not a complete 22-package release.

These options are implemented in [Sdk.props](../../src/RPF.Sdk/Sdk/Sdk.props) and [Sdk.targets](../../src/RPF.Sdk/Sdk/Sdk.targets). Set properties in the project or pass `-p:Name=Value`.

| Option | Default / accepted values | Purpose |
| --- | --- | --- |
| `UseWPF` | Preserve the application's `true` setting | Enables WPF compatibility, XAML generation and automatic UI package references |
| `RPFBackend` | Automatic; `WindowsWpf` or `Portable` | Selects backend; Windows WPF design-time selection can override the effective backend |
| `RPFVersion` | Version embedded by the packed SDK | Runtime dependency version override; normally leave it aligned with the SDK package |
| `RPFIncludeNativeGeometry` | Not enabled; `true` opts in | Adds `RPF.Native` to portable executable projects; geometry is managed and carries no native assets |
| `RPFEnableLinuxDbus` | Off; `true` opts in | Adds managed `RPF.Linux.DBus` to portable applications or libraries, including headless projects; connections open only on Linux. See [Linux D-Bus](../linux-dbus.md). |
| `RPFEnableLinuxAtSpi` | Off; `true` opts in | Adds managed `RPF.Linux.AtSpi` (and `RPF.Accessibility`) to portable applications. It serves the automation tree to Linux screen readers once the application calls `AtSpiBridgeWatcher.WatchAsync` or `AtSpiBridge.StartAsync`. See [Linux accessibility](../linux-atspi.md). |
| `RPFEnableWebBrowser` | `true`; `false` opts out for portable executables | Adds the lazy default `RPF.Browser.Servo` provider; external engine deployment remains separate |
| `RPFEnableMedia` | `true` for portable executables; `false` opts out | Adds the lazy default `RPF.Media` provider |
| `RPFEnableViewport3D` | `true` for portable executables; `false` opts out | Adds the lazy default `RPF.Viewport` provider |
| `RPFOptionalNativeAssetsRoot` | Unset | Explicit reviewed native engine root (for example Servo) with direct RID subdirectories |
| `RPFStageServoEngine` | `false` | Stage the reviewed Servo engine from the selected RID subdirectory for a portable browser-enabled app |
| `RPFOptionalNativeNoticesRoot` | Required with an optional engine root | Configuration-specific notices and provenance copied under `licenses/optional-native` |
| `RPFOptionalNativeDependency` item | None | Explicit additional native files copied to the application directory |
| `RPFOptionalNativeTreeFile` item | None | Explicit additional native files copied to their application-relative `DestinationPath` in build and publish outputs |
| `RPFIncludeNativeDebugSymbols` | Not enabled; `true` retains them | Keeps native PDBs during portable Release publish |
| `RPFCompilerPath` | SDK `tools/net10.0/RPF.Xaml.Compiler.dll` | Advanced replacement compiler path; missing compiler is `RPF0005` |
| `RPFGeneratedDirectory` | `$(BaseIntermediateOutputPath)rpf-xaml/$(Configuration)/$(TargetFramework)` | Advanced generated C# directory override; isolate concurrent builds |
| `TargetFramework` / `TargetFrameworks` | Application-defined .NET 10/11 target(s) | Managed targets; Windows suffix is stripped on portable WPF builds |
| `RuntimeIdentifier` | Unset for host builds | Selects deployment OS/architecture and contributes to automatic backend selection |
| `RuntimeIdentifiers` | Standard optional restore list | Lists possible RIDs for restore; plural does not select a backend or publish every RID |
| `ManagePackageVersionsCentrally` | Standard MSBuild/NuGet setting | Automatic RPF references use `VersionOverride` under central package management |
| `RPFWindowsPackageReference` item | None | Additional PackageReferences for the native backend |
| `RPFPortablePackageReference` item | None | Additional PackageReferences for the portable backend |
| `RPF_FONT_PATH` environment variable | Discovered installed font | Portable font file selection; not an MSBuild property |

`RPFEffectiveBackend`, `RPFPortableWpf`, `RPFOriginalTargetFramework`, `RPFWindowsTarget` and `RPFGeneratedFullPath` are computed implementation properties, not independent backend switches. `EnableWindowsTargeting=true` is set by SDK props so Windows-targeted project evaluation can occur on other hosts.

For external native files that require a directory layout, list each reviewed file and its destination. For example, a Windows x64 payload may need a GStreamer plugin and its scanner in separate directories.

```xml
<ItemGroup Condition="'$(RuntimeIdentifier)' == 'win-x64'">
  <RPFOptionalNativeTreeFile Include="$(RPFOptionalNativeAssetsRoot)/win-x64/lib/gstreamer-1.0/gstcoreelements.dll"
                             DestinationPath="lib/gstreamer-1.0/gstcoreelements.dll" />
  <RPFOptionalNativeTreeFile Include="$(RPFOptionalNativeAssetsRoot)/win-x64/libexec/gstreamer-1.0/gst-plugin-scanner.exe"
                             DestinationPath="libexec/gstreamer-1.0/gst-plugin-scanner.exe" />
</ItemGroup>
```

Set `RPFOptionalNativeAssetsRoot`, an explicit desktop `RuntimeIdentifier`, and `RPFOptionalNativeNoticesRoot` containing the licenses, notices and provenance for the selected files. Use forward slashes for destination separators. Path components use ASCII letters, digits, underscores and hyphens, with single dots between parts. Destination matching for optional native files is case-insensitive. The SDK stages the declared files. The application distributor must verify the dependency closure, licenses and runtime loader configuration for each selected payload.

For a reviewed Windows or Fedora x64 Servo payload, the distribution tool verifies a per-file inventory and generates the SDK import. See [Stage a reviewed Servo native distribution](../servo-native-distribution.md).

Backend-specific compatible packages can be selected while keeping application source unchanged:

```xml
<ItemGroup>
  <RPFWindowsPackageReference Include="Vendor.WindowsControls" Version="1.0.0" />
  <RPFPortablePackageReference Include="Vendor.PortableControls" Version="1.0.0" />
</ItemGroup>
```

The vendor names are illustrative, not packages provided by RPF. Supply real compatible replacements and ensure their APIs match your application. These items add selected references; they do not remove an unconditional `PackageReference`. Remove or condition the original Windows-only reference. Item metadata is preserved, including `VersionOverride` for central package management.

| Project/backend | Packages automatically added when `UseWPF=true` |
| --- | --- |
| Native Windows app/library | `RPF.Reactive` alongside Microsoft WPF |
| Portable app/library (migrated foundation source) | `RPF.PresentationFramework` and six theme packages (`Aero`, `Aero2`, `AeroLite`, `Classic`, `Luna`, `Royale`); `RPF.Reactive`, `RPF.System.Xaml`, `RPF.Input.Manipulations`, `RPF.UIAutomationTypes`, `RPF.UIAutomationClient`, `RPF.UIAutomationProvider`, `RPF.ReachFramework`, `RPF.System.Printing`, `RPF.WindowsBase.Canonical`, `RPF.WindowsBase.Facade` |
| Portable `Exe` / `WinExe`, additionally | `RPF.Wpf.Skia`, `RPF.Platform`, `RPF.Platform.Linux`, `RPF.Wpf.Compatibility`, `RPF.Baml`; `RPF.Browser.Servo`, `RPF.Media` and `RPF.Viewport` unless opted out; `RPF.Native` only when opted in |

[RPF.Ribbon](../../src/RPF.Ribbon/README.md) is an optional explicit package for `RibbonControlLength`, `RibbonControlLengthConverter` and `RibbonControlLengthUnitType` in the canonical `System.Windows.Controls.Ribbon` assembly. Add it at the matching artifact version through `RPFPortablePackageReference` for a project that selects both backends, or a `PackageReference` in a portable-only/headless project. The SDK does not add it automatically. Ribbon controls, layout, rendering, resources and themes remain unsupported.

[RPF.Input.Manipulations](../../src/RPF.Input.Manipulations/README.md) supplies the BCL-only fifteen-type manipulation/inertia processor, parameter, behavior and event contract in `System.Windows.Input.Manipulations`. The SDK adds it for portable `UseWPF=true` projects through both normal and central package management references. Core/headless projects can reference it explicitly at the matching artifact version. Manual processor and event usage is supported within the [accepted source scope](../validation/manipulations-processors-2026-10-17/README.md); native gesture integration remains unverified.

The [verified version-538 delivery record](../validation/manipulations-package-delivery-2026-10-17/README.md) covers all fifteen manipulation types/171 owner rows in the complete 21-package local feed: 12 actual SDK consumer cases, 48 evaluation-only cases and 50 CLI tests. Separate metadata/archive guards pass; the original compound-shell exit 1 remains recorded alongside independently successful post verification. Native gestures, whole SDK, signing and release acceptance remain unverified.

The historical [twenty-one-package integration record](../validation/manipulations-package-integration-2026-10-17/README.md) covers the actual version-525 Linux feed: 50/50 CLI cases, twelve actual package restore/build/run/publish/run cases and forty-eight SDK evaluation-only cases. Evaluation results do not establish Windows WPF or portable bootstrap compilation/runtime; full SDK, native, signing and release acceptance remain HOLD.

Portable executable defaults use atomic registration, preserve caller-owned providers, and retire only their own instances through the actual generated application lifecycle. Strict managed validation passed 4,350 tests across 18 project/framework pairs. Local inspection also passed all seventeen .NET 10 package contracts at the explicit expected MinVer version `0.1.0-preview.0.127`; optional media/viewport packages remain managed-only. This historical receipt is separate from current .NET 10/11 package and six-RID release validation. Selected Linux native generated-entry-point fixtures passed rendering, constructor-failure cleanup and close-callback-failure cleanup with real window/media/viewport providers. See [desktop SDK provider setup](../desktop-media-viewport-sdk.md) and its [validation record](../validation/media-viewport-sdk/README.md) for source identities, independent held-frame retirement and the Cancel-status limitation. These checks do not establish full WPF parity, a new native payload publication, Windows/macOS execution, physical audio, hardware performance or all decoder/audio worker retirement.


Rendering and platform services use composition; WPF-shaped public types retain the inheritance needed for API compatibility. [Architecture](../architecture-and-compatibility.md#composition) lists the responsibilities of each package. Without `UseWPF=true`, the SDK does not automatically supply the WPF compatibility graph; reference the desired core/headless packages explicitly, as [ReactiveFrame.csproj](../../validation/ReactiveFrame/ReactiveFrame.csproj) does.
