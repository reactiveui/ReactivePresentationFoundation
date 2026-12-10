# Reactive Presentation Foundation (RPF)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="assets/branding/rpf-header-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="assets/branding/rpf-header-light.png">
  <img alt="Reactive Presentation Foundation — Build once. Run everywhere. Reactively." src="assets/branding/rpf-header-light.png" width="1200">
</picture>

**Build desktop applications with WPF-style XAML and C#, sharing source across Windows, Linux and macOS.** RPF is a development-preview framework with an independently authored portable presentation runtime. Its MSBuild SDK can select Microsoft WPF on Windows or compile supported XAML for RPF's portable runtime, which uses managed platform integration and Skia rendering.

RPF is useful when you want to try an existing WPF application on another desktop OS, share controls and view models, or build a new application with familiar layout, binding and resources. It is not yet a complete WPF replacement: check your controls, XAML, native integrations and dependencies on every target. Windows and Linux have scoped execution evidence; macOS builds and execution need validation on your own target. See [current status](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/current-state.md) and the [missing API inventory](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/missing-api-by-assembly.md).

## Get started

Obtain a matching `ReactiveUI.RPF.Sdk` and runtime package set from a verified release artifact or a local feed. Public NuGet publication is a separate release step; do not assume a package version is available. Install a suitable .NET SDK for your application and the .NET 10 runtime used by the packaged XAML compiler. The repository targets .NET 10 and 11 and builds with the latest .NET 11 SDK.

Configure your package feed. Use the actual SDK package version in your project declaration. An existing WPF application can start by changing its project SDK while keeping its XAML and code-behind:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/YOUR_PACKAGE_VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

```sh
dotnet restore MyApp.csproj
dotnet run --project MyApp.csproj -p:RPFBackend=Portable
```

On Windows, omit the backend option to use native WPF by default for a Windows-targeted project. On Linux and macOS, the portable backend is selected for this project shape. On macOS, this Windows-targeted project normalizes to plain `net10.0` and does not select the Cocoa backend; a macOS-targeted framework, workload and matching package assets are needed, and that route is not yet validated. Linux requires a working Wayland session and native dependencies; optional browser, media and 3D features have additional prerequisites. See [installation and migration](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/getting-started.md), [platforms](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/platforms-and-targeting.md), and [troubleshooting](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/troubleshooting.md).

## What you can build

- Windows, layouts and interactive controls using supported XAML, code-behind, routed events, styles and templates.
- Data-driven views with `DataContext`, bindings, change notifications and observable collections. The optional [compiled binding extension](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/compiled-bindings.md) provides typed paths within its documented scope.
- Reactive property and event streams, dispatcher scheduling and scoped animations; see [reactive programming](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/reactive-programming.md).
- Text editing and partial document support, plus optional browser, media and 3D integrations with their own dependencies and limits.

The [Operations Dashboard](samples/OperationsDashboard/README.md) is the main interactive showcase, bringing together the control catalog, interaction, layout, media and rich-text labs. [SDK-switch fixture](validation/COHORTS.md) shows one source project using either backend; the [samples guide](samples/README.md) explains the focused examples and validation fixtures. Repository samples need the local packages prepared first.

## Publish for desktop

Choose a runtime identifier (RID) for the destination and test the resulting application on that OS. For example:

```sh
dotnet publish MyApp.csproj -c Release -r win-x64 --self-contained false -p:RPFBackend=Portable
dotnet publish MyApp.csproj -c Release -r linux-x64 --self-contained false -p:RPFBackend=Portable
# macOS requires a macOS-targeted project and matching Cocoa assets; see the platform guide.
```

Framework-dependent output requires the matching .NET runtime on the destination. Other desktop RIDs include `win-arm64`, `linux-arm64`, `osx-x64` and `osx-arm64`. A RID alone does not prove that a feature or external native dependency works on that machine. See [build and publish](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/build-and-publish.md).

## Explore the documentation

| I want to… | Guide |
| --- | --- |
| Install packages or migrate WPF source | [Getting started](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/getting-started.md) |
| Choose a backend, framework or OS | [Platforms and targeting](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/platforms-and-targeting.md) |
| Use controls, binding, resources and templates | [Controls and XAML](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/controls-and-xaml.md) |
| Explore APIs and examples | [API and examples](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/api-and-examples.md) |
| Use text, browser, media or 3D | [Text and documents](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/text-and-documents.md) · [Browser, media and 3D](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/browser-media-and-3d.md) |
| Diagnose a build or runtime issue | [Troubleshooting](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/consumer/troubleshooting.md) |
| Find detailed contracts and validation | [Documentation index](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/README.md) · [Validation](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/validation/README.md) |

The portable implementation does not yet offer full WPF API or behavioral parity, arbitrary third-party binary/BAML compatibility, or complete accessibility, IME, printing, interop and presentation-wide Native AOT support. Consult the [control ledger](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/control-compatibility.md) and test the features your application uses. RPF is licensed under the [MIT license](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/LICENSE); external engines and libraries have their own licenses.

## Sponsors

[JetBrains](https://www.jetbrains.com/) gives ReactiveUI's maintainers licences for its tools through its
[open source support programme](https://www.jetbrains.com/community/opensource/).
[Anthropic](https://www.anthropic.com/) supports them with [Claude](https://claude.com/) through
[Claude for Open Source](https://claude.com/contact-sales/claude-for-oss).
[OpenAI](https://openai.com/) supports them with [Codex](https://openai.com/codex/) through
[Codex for Open Source](https://developers.openai.com/community/codex-for-oss).
[Snyk](https://snyk.io/) gives the maintainers access to security tools through its
[Secure Developer Program](https://snyk.io/open-source/).

[![JetBrains](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/jetbrains.svg)](https://www.jetbrains.com/)
[![Claude by Anthropic](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/claude.svg)](https://claude.com/)
[![OpenAI](https://raw.githubusercontent.com/reactiveui/website/main/docs/images/sponsors/openai.svg)](https://openai.com/codex/)
[![Sponsored by Snyk](https://raw.githubusercontent.com/reactiveui/website/e37a112f97ea2e9ea54b21bb7ed9e56df034d618/docs/images/sponsors/snyk.svg)](https://snyk.io/)

See [our sponsors](https://www.reactiveui.net/sponsors/) for more information.
JetBrains, Claude, Anthropic, OpenAI and Codex names and logos are trademarks of their respective owners.
Snyk and the Snyk logo are trademarks of Snyk Ltd.
