# Install the SDK

[Docs](../README.md) > [Getting started](README.md) > Install the SDK

**In one line:** `ReactiveUI.RPF.Sdk` is the package that tells `dotnet` how to build an RPF project.

RPF comes as NuGet packages. A NuGet package is a library you download and add to a project.

To install RPF, you install the .NET tools and tell NuGet where the packages are. Then you name the SDK in your project file.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    net(["1. Install the .NET 11 SDK and the .NET 10 runtime"]):::neutral
    feed(["2. Tell NuGet where the RPF packages are"]):::neutral
    name(["3. Name ReactiveUI.RPF.Sdk in your project file"]):::model
    build(["4. Build: the SDK adds the runtime packages"]):::view
    net --> feed
    feed --> name
    name --> build
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Install .NET

Install two things:

| Install | Why you need it |
| --- | --- |
| .NET 11 SDK | It builds and runs your project. |
| .NET 10 runtime | The portable XAML compiler runs on .NET 10. |

The .NET SDK holds the tools that build your project. You run them with the `dotnet` command.

> [!WARNING]
> **Watch out: install the .NET 10 runtime too.** A newer runtime does not replace the .NET 10 runtime.

Check what you have:

```sh
dotnet --version
dotnet --list-runtimes
```

The list must include a line that starts with `Microsoft.NETCore.App 10.`.

## Tell NuGet where the packages are

A package feed is a place NuGet downloads packages from. It can be a web address or a folder of package files.

You need the `ReactiveUI.RPF.Sdk` package and the matching RPF runtime packages. If they come from a private feed or a folder, add a `NuGet.Config` file next to your project:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="rpf" value="/home/you/packages/rpf" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
</configuration>
```

Change the `rpf` value to your folder or feed address. Keep `nuget.org`, because RPF packages depend on other packages there.

If your normal NuGet sources already contain the RPF packages, you do not need this file.

## Name the SDK in your project

The first line of a project file names its SDK. A normal .NET project says `Microsoft.NET.Sdk`. An RPF project says `ReactiveUI.RPF.Sdk` and a version:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

Replace `VERSION` with the version of the `ReactiveUI.RPF.Sdk` package you have. `UseWPF` turns on XAML and the UI libraries.

> [!IMPORTANT]
> **Limit: a portable app needs `ImplicitUsings`.** The startup code that the SDK adds does not build without it. Keep `<ImplicitUsings>enable</ImplicitUsings>` in every app project.

> [!WARNING]
> **Watch out: no `PackageReference` for the SDK.** The `Sdk` attribute is enough. The SDK then adds the runtime packages for you.

## Set the version once for many projects

A solution with several projects can keep the version in one place. Add a `global.json` file in the solution folder:

```json
{
  "msbuild-sdks": {
    "ReactiveUI.RPF.Sdk": "VERSION"
  }
}
```

Each project then names the SDK without a version:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk">
```

## Keep RPF versions the same

> [!NOTE]
> **Use one version for all packages.** All RPF packages in an app must match.

The SDK already asks for runtime packages that match its own version.

Some packages you add yourself, such as `RPF.Ribbon`. Give them the same version as the SDK.

## Go deeper

### How it works

The SDK is two MSBuild files around the normal .NET SDK.

| Step | File | What happens |
| --- | --- | --- |
| 1 | `Sdk.props` | Sets `EnableWindowsTargeting`, imports `Microsoft.NET.Sdk` and sets `RPFVersion` to the SDK package version. |
| 2 | Your project file | Your properties and items apply. |
| 3 | `Sdk.targets` | Picks the backend, adds `PackageReference` items and imports the normal .NET targets. |
| 4 | `DesktopNativeAssets.targets` | Imported only for `Portable` apps (`Exe` or `WinExe`) with `UseWPF`. |

- `EnableWindowsTargeting` lets a `-windows` project build on Linux and macOS.
- The SDK package holds the XAML compiler in `tools/net10.0/`. The SDK runs it with the `dotnet` command.
- A library gets the UI packages. Only an app gets the window, drawing and media packages.
- An app also gets one source file, `WpfBootstrap.cs`, which holds the startup code.

[Project options](project-options.md) lists the packages and properties.

### Extend or replace it

**Central package management** keeps package versions in a `Directory.Packages.props` file. The RPF SDK works with it. When `ManagePackageVersionsCentrally` is `true`, the SDK checks each package it adds:

| Your `Directory.Packages.props` | Version used |
| --- | --- |
| Has a `PackageVersion` for the package | Your version. Keep it equal to the SDK version. |
| Has none | The SDK sets `VersionOverride` to `RPFVersion`. |

Without central package management, the SDK writes `Version="$(RPFVersion)"` on each reference. You can set `RPFVersion` in your project to ask for another runtime version.

> [!WARNING]
> **Watch out: a changed `RPFVersion` can mix versions.** The XAML compiler comes from the SDK package, so it keeps the SDK version.

### Source

- `src/RPF.Sdk/Sdk/Sdk.props`
- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Sdk/RPF.Sdk.csproj`

## See also

- [Build your first app](your-first-app.md)
- [Project options](project-options.md)
- [Troubleshooting](troubleshooting.md)
