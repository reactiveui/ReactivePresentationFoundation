# Reactive Presentation Foundation (RPF)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/reactiveui/ReactivePresentationFoundation/main/assets/branding/rpf-header-dark.svg">
  <img alt="Reactive Presentation Foundation" src="https://raw.githubusercontent.com/reactiveui/ReactivePresentationFoundation/main/assets/branding/rpf-header-light.png" width="1200">
</picture>

**Build desktop applications with WPF-style XAML and C#, sharing source across Windows, Linux and macOS.** RPF is a development-preview framework with an independently authored portable presentation runtime. Its MSBuild SDK can select Microsoft WPF on Windows or compile supported XAML for RPF's portable runtime, which uses managed platform integration and Skia rendering.

RPF is useful when you want to try an existing WPF application on another desktop OS, share controls and view models, or build a new application with familiar layout, binding and resources. It is not yet a complete WPF replacement: check your controls, XAML, native integrations and dependencies on every target. Windows and Linux have scoped execution evidence; macOS builds and execution need validation on your own target. See [current status](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/current-state.md) and the [missing API inventory](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/missing-api-by-assembly.md).

## Get started

Obtain a matching `RPF.Sdk` and runtime package set from a verified release artifact or a local feed. Public NuGet publication is a separate release step; do not assume a package version is available. Install a suitable .NET SDK for your application and the .NET 10 runtime used by the packaged XAML compiler. The repository currently targets .NET 10 and 11; see its [SDK pin](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/global.json).

Configure your feed and resolve the actual SDK package version in `global.json`:

```json
{
  "msbuild-sdks": { "RPF.Sdk": "YOUR_PACKAGE_VERSION" }
}
```

Replace the placeholder with the version in your feed. An existing WPF application can start by changing its project SDK while keeping its XAML and code-behind:

```xml
<Project Sdk="RPF.Sdk">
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

For a runnable example, [WpfSdkSwitch](https://github.com/reactiveui/ReactivePresentationFoundation/tree/main/samples/WpfSdkSwitch) shows one source project using either backend. [TaskBoard](https://github.com/reactiveui/ReactivePresentationFoundation/tree/main/samples/TaskBoard) demonstrates templates, collections and two-way binding. [ControlGallery](https://github.com/reactiveui/ReactivePresentationFoundation/tree/main/samples/ControlGallery) explores controls and styles. Repository samples need the local packages prepared first.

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
