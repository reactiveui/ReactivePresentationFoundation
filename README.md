# Reactive Presentation Foundation (RPF)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/rpf-header-dark.svg">
  <source media="(prefers-color-scheme: light)" srcset="assets/branding/rpf-header-light.svg">
  <img alt="Reactive Presentation Foundation — Build once. Run everywhere. Reactively." src="assets/branding/rpf-header-light.png" width="1200">
</picture>

RPF is a development-preview framework for sharing WPF application and control-library source between Microsoft WPF on Windows and an independently authored portable runtime. `RPF.Sdk` selects the backend and compiles supported source XAML. The portable stack uses C#, ReactiveUI.Primitives and CPU Skia rendering, with managed desktop, media and browser integrations.

**Portable WPF compatibility is incomplete.** An SDK change starts a migration; applications still need checks for unsupported controls, Windows dependencies, XAML features and platform behavior. Windows native builds use Microsoft WPF. Desktop compatibility is the priority; Android and iOS remain experimental roadmap work.

## Get started

Use the SDK pinned in [global.json](global.json), currently `11.0.100-rc.2.26504.105`, with the .NET 10 runtime installed for the packaged XAML compiler. Repository runtime libraries target **.NET 10 and .NET 11**. Historical .NET 8/9 receipts describe earlier builds.

Obtain a matching SDK/runtime package set from verified build artifacts or create a local feed. Configure NuGet and resolve `RPF.Sdk` at the actual package version before using this project shape:

```xml
<Project Sdk="RPF.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

Keep the application's XAML and code-behind for the first migration check. A Windows-targeted application on Windows defaults to native WPF. Force the portable route explicitly when comparing implementations:

```text
dotnet run --project samples/WpfSdkSwitch -c Release -p:RPFBackend=Portable
```

Repository samples require the local package feed and generated SDK-version settings first. Follow [getting started](docs/consumer/getting-started.md) for package creation, external-application setup and Linux prerequisites. [Backend selection and targeting](docs/consumer/platforms-and-targeting.md) explains host/RID selection and multiple TFMs. NuGet publication is an independent release opt-in, disabled by default.

## What is available

| Area | Current implementation and guide |
| --- | --- |
| Application and controls | Startup, windows, dispatcher, layout and common interactive controls; [controls and XAML](docs/consumer/controls-and-xaml.md) lists supported scenarios. |
| Binding and resources | Runtime binding, observable collections, styles, triggers and templates; see [binding guidance](docs/consumer/controls-and-xaml.md#bindings-resources-and-templates-in-practice). |
| Compiled binding extension | Opt-in typed `x:Bind` paths and `x:DataType` for visual and nonvisual dependency properties; see [compiled bindings](docs/compiled-bindings.md). Ordinary WPF bindings remain available. |
| Text and documents | Editable text, inline formatting and embedded content, partial FlowDocument/RichTextBox editing and serialization; see [text and documents](docs/consumer/text-and-documents.md). |
| Drawing and reactive APIs | Retained Skia drawing, property/event streams, scoped animation and dispatcher-backed scheduling; see [reactive programming](docs/consumer/reactive-programming.md). |
| Browser | Managed bridge to an external Servo engine, with scoped Linux navigation, script and rendering evidence; see [browser deployment](docs/consumer/browser-media-and-3d.md). |
| Media and 3D | Managed media transport with FFmpeg/audio prerequisites, Media3D contracts and managed software viewport rendering; see [media and 3D](docs/consumer/browser-media-and-3d.md). |
| Development tools | Local packaging, RID publishing, native WPF design-time selection and Rider/VS Code portable previews; see [editors and designers](docs/consumer/designers-and-mobile.md). |

Full WPF API/behavior parity, arbitrary BAML and third-party binaries, complete document/printing, accessibility, IME, interop, virtualization, effects and animation trees remain incomplete. Windows and Linux have scoped runtime evidence; packaged RID names and CI configuration do not establish execution on every architecture or macOS. Core and browser Native AOT probes do not establish Native AOT support for the entire presentation stack.

See [current state and validation boundaries](docs/current-state.md), the [control ledger](docs/control-compatibility.md) and the [desktop backlog](docs/desktop-compatibility-backlog.md). API declaration inventories are dated snapshots, not functional compatibility percentages.

## Build and validate the repository

Start with the [repository build guide](docs/consumer/repository-and-releases.md) and [validation entry points](validation/README.md). Native-engine prerequisites vary by route; skipped packaging requires an existing prepared feed.

```text
dotnet build RPF.slnx -c Release
dotnet run tools/Build.cs -- pack
dotnet run tools/Build.cs -- verify --skip-pack
```

Tests use TUnit and Microsoft.Testing.Platform. [Windows](validation/current/windows.md) and [Fedora Linux](validation/current/linux.md) retain the 24 October full-suite and packaged-application results, including skips, prerequisites and limitations. They are recorded evidence, not tests rerun by this documentation update. The [Fedora WSL2 setup](docs/fedora-wsl2-setup.md) supplies a reproducible Windows-hosted Linux environment.

The active window/input/media/viewport paths are managed; ordinary portable development does not require Rust. Legacy Rust projects remain in the repository for their documented routes. External engine libraries, codecs, audio services and graphics drivers still have deployment and licensing requirements. See the [native migration record](docs/rust-native-aot-migration.md).

Use [repository cleanup](docs/repository-cleanup.md) to reclaim generated output safely. Historical validation logs are retained in a checksum-indexed archive; [restoration instructions](validation/README.md) explain how to replay older cohorts.

## Documentation and samples

- [Consumer guide](docs/consumer/README.md): installation, migration, deployment and troubleshooting.
- [Documentation index](docs/README.md): feature contracts, API guides and retained validation dossiers.
- [WpfSdkSwitch](samples/WpfSdkSwitch): minimal shared-source SDK migration.
- [CompatibilityApp](samples/CompatibilityApp) and [CompatibilityControls](samples/CompatibilityControls): reusable control-library integration.
- [ControlGallery](samples/ControlGallery), [TaskBoard](samples/TaskBoard) and [OperationsDashboard](samples/OperationsDashboard): controls, binding and reactive application scenarios.
- [MultiBinding sample](samples/MultiBindingParitySample/README.md) and [compiled binding sample](samples/CompiledBindingsSample/README.md): focused binding workflows.

Contributing agents must use the [durable work queue](.agents/README.md) to claim disjoint scopes and record verification and remaining actions. See [release/signing](docs/releasing.md), [licensing](docs/licensing.md) and the [MIT license](LICENSE).
