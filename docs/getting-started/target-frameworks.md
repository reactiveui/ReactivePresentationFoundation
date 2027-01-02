# Target frameworks

[Docs](../README.md) > [Getting started](README.md) > Target frameworks

**In one line:** a target framework is the .NET version your project builds for, such as `net11.0`.

RPF packages support .NET 10 and .NET 11.

## Choose a target framework

```xml
<PropertyGroup>
  <TargetFramework>net11.0</TargetFramework>
  <UseWPF>true</UseWPF>
</PropertyGroup>
```

| Target framework | Choose it when |
| --- | --- |
| `net11.0` | You start a new app that uses the RPF runtime on Windows and Linux. |
| `net11.0-windows` | You have a WPF app, or you want Microsoft's WPF on Windows. |
| `net11.0-macos` | Your app runs on macOS. |

Start a new app on .NET 11, the newer version. Use `net10.0`, `net10.0-windows` or `net10.0-macos` if you must stay on .NET 10. For example, your team might use only long-term support (LTS) releases, and .NET 10 is one.

Versions older than .NET 10 are not supported.

> [!NOTE]
> **Portable builds need .NET 10.** Install the [runtime](installation.md#install-net), whatever you target.

## Build a Windows target on the portable backend

When the `Portable` [backend](backends-and-platforms.md) builds a `-windows` project, the SDK changes the build:

- It removes the `-windows` part. `net10.0-windows` builds as `net10.0`.
- It clears the Windows platform settings.
- It removes the references to Microsoft's desktop libraries.
- It compiles your XAML with the RPF compiler.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Project(["net11.0-windows project"]):::vm --> Rename(["Build as net11.0"]):::neutral
    Rename --> Clear(["Clear Windows settings"]):::neutral
    Clear --> Remove(["Remove Microsoft desktop libraries"]):::neutral
    Remove --> Compile(["Compile XAML with RPF"]):::model
    Compile --> Output(["Output in bin/Debug/net11.0/"]):::neutral
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Your project file does not change. The output folder uses the shorter name, such as `bin/Debug/net10.0/`.

> [!WARNING]
> **Watch out: conditions on `-windows`.** A `Condition` in your project that looks for `-windows` can give a different answer during a portable build. Test `RPFBackend` or the operating system instead.

## Go deeper

### How it works

The rewrite happens in `Sdk.targets`, only when the effective backend is `Portable` and `UseWPF` is on.

| Step | Detail |
| --- | --- |
| Keep the original | `RPFOriginalTargetFramework` holds the value you wrote. |
| Rename | A target with `-windows` is cut at the first `-`. |
| Clear | `TargetPlatformIdentifier`, `TargetPlatformVersion` and `SupportedOSPlatformVersion` become empty. A `-macos` target keeps the version. |
| Remove | The `Microsoft.WindowsDesktop.App` references go, and so does the `WindowsBase` facade from the .NET reference pack. |
| Generate | XAML output goes to `obj/rpf-xaml/<Configuration>/<TargetFramework>/`, with the shorter name. |

A `-macos` target is not renamed. The Cocoa window backend exists only in the `-macos` builds of `RPF.Platform`. So on a Mac the SDK adds `-macos` to the target of an app after these steps. It does not do so for a library, for a runtime identifier of another system, or when `RPFUseMacTargetFramework` is `false`.

Without `UseWPF`, the SDK leaves the target framework alone.

### Exceptions and edge cases

| Code | Cause |
| --- | --- |
| `RPF0006` | `WindowsWpf` with `UseWPF` and a target without `-windows`. The .NET SDK usually stops first, with `NETSDK1136`. |
| `RPF0011` | A target other than the .NET 10 or .NET 11 ones reaches `RPF.System.Xaml`. |

### Differences from WPF

A WPF project needs a `-windows` target. A `Portable` project does not.

### Extend or replace it

**Build for more than one .NET version.** A project can list several targets in `TargetFrameworks`.

> [!WARNING]
> **Watch out: two targets become one.** Do not list both `net10.0` and `net10.0-windows` for a portable build. Both become `net10.0`, so the two builds write over each other.

Choose the list by backend instead:

```xml
<Project Sdk="RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
    <TargetFrameworks Condition="'$(RPFBackend)' != 'Portable'">net10.0-windows;net11.0-windows</TargetFrameworks>
    <TargetFrameworks Condition="'$(RPFBackend)' == 'Portable'">net10.0;net11.0</TargetFrameworks>
  </PropertyGroup>
</Project>
```

Replace `VERSION` with your `RPF.Sdk` package version. Then pass the backend each time:

```sh
dotnet build -p:RPFBackend=WindowsWpf
dotnet build -p:RPFBackend=Portable
```

If a `Directory.Build.props` file already sets `TargetFramework`, clear it in the project with `<TargetFramework />`.

**Keep both kinds of target.** You can keep a plain target and a Windows target together. Then name one target and one backend in each command:

```xml
<PropertyGroup>
  <TargetFrameworks>net11.0;net11.0-windows</TargetFrameworks>
  <UseWPF>true</UseWPF>
</PropertyGroup>
```

```sh
dotnet build -f net11.0-windows -p:RPFBackend=WindowsWpf
dotnet build -f net11.0 -p:RPFBackend=Portable
```

A portable build of all targets at once would build `net11.0` twice.

### Source

- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Platform/PlatformBootstrap.cs`
- `build/tasks/SystemWindowsExtensionsOwner/ValidateExtensionsOwner.cs`

## See also

- [Backends and platforms](backends-and-platforms.md)
- [Build and publish](build-and-publish.md)
