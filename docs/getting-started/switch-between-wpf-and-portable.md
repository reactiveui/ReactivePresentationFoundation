# Switch between WPF and Portable

[Docs](../README.md) > [Getting started](README.md) > Switch between WPF and Portable

**In one line:** one property, `RPFBackend`, swaps the libraries your app is built on, and every project in the app must switch together.

Your XAML and C# stay the same. What changes is the set of libraries underneath them.

## See what the switch changes

| | `WindowsWpf` | `Portable` |
| --- | --- | --- |
| Libraries your code compiles against | Microsoft's `PresentationFramework`, `PresentationCore` and `WindowsBase` | RPF's own assemblies, with the same names and the same API |
| Who draws the window | Windows | RPF, with Skia |
| XAML compiler | Microsoft's | RPF's portable XAML compiler |
| Reactive members such as `ObserveText()` | Yes, from the `RPF.Reactive` package | Yes, built in |
| `RPF_PORTABLE` symbol | Not defined | Defined |
| Target framework it needs | One that ends in `-windows` | Any. A `-windows` ending is removed for you. |
| Runs on | Windows | Windows, Linux and macOS |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Code(["Your XAML and C#"]):::view --> Switch(["RPFBackend"]):::neutral
    Switch -->|"WindowsWpf"| Ms(["Microsoft's WPF libraries"]):::model
    Switch -->|"Portable"| Rpf(["RPF's libraries"]):::vm
    Ms --> Win(["Windows"]):::neutral
    Rpf --> All(["Windows, Linux and macOS"]):::neutral
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Switch for one build

Pass the property on the command line. This is the safest way, because it reaches every project your app references.

```sh
dotnet run -p:RPFBackend=Portable
dotnet run -p:RPFBackend=WindowsWpf
```

The same works for `dotnet build`, `dotnet test` and `dotnet publish`.

## Make one project build both ways

`WindowsWpf` needs a target framework that ends in `-windows`. `Portable` does not. So let the target framework follow the backend:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <TargetFramework Condition="'$(RPFBackend)' == 'WindowsWpf'">net11.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

A plain `dotnet run` now builds `Portable`. Add `-p:RPFBackend=WindowsWpf` to build on Microsoft's WPF.

> [!WARNING]
> **Watch out: order matters inside a project file.** MSBuild reads the file from top to bottom. If you set `RPFBackend` in this file, put it above the `TargetFramework` lines. If it comes after them, a `WindowsWpf` build stops with `NETSDK1136`. A value from the command line or `Directory.Build.props` is read first, so it works.

> [!TIP]
> **A `-windows` target needs no condition.** This applies if your project already targets `net11.0-windows`. `Portable` removes the `-windows` ending for you.

## Fix the choice in the project

To always use one backend, set it in a file named `Directory.Build.props` in the folder above your projects. MSBuild reads that file for every project under it.

```xml
<Project>
  <PropertyGroup>
    <RPFBackend>Portable</RPFBackend>
  </PropertyGroup>
</Project>
```

> [!WARNING]
> **Watch out: a setting in one project file stays in that project.** If you set `RPFBackend` only in the app's project file, the libraries it references still choose for themselves. Use the command line or `Directory.Build.props`, so every project gets the same value.

## Switch your own libraries too

A control library is compiled against one set of libraries. It must match the app that uses it.

1. Build each library with `ReactiveUI.RPF.Sdk`, and set `UseWPF` to `true`.
2. Give it the same target framework condition as the app.
3. Switch with the command line or `Directory.Build.props`.

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <TargetFramework Condition="'$(RPFBackend)' == 'WindowsWpf'">net11.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

| The app is | The library is | What happens |
| --- | --- | --- |
| `Portable` | `Portable` | It works. |
| `WindowsWpf` | `WindowsWpf` | It works. |
| `Portable` | Built for Microsoft's WPF | It can load in some cases. See [precompiled WPF assemblies](../platform/precompiled-wpf-assemblies.md). |
| `WindowsWpf` | `Portable` | The build stops with `RPF0011`. Remove the portable library from that build. |

> [!IMPORTANT]
> **Limit: a third-party WPF library does not switch.** It was compiled once, against Microsoft's WPF. On `Portable` it loads only through the partial support for precompiled assemblies. Ask for its source, or keep the screens that use it in your `WindowsWpf` build.

## Use a package on one backend only

Some packages work on one backend only. List them with the two SDK items. The SDK adds each one to the matching build.

```xml
<ItemGroup>
  <RPFWindowsPackageReference Include="Contoso.WpfOnly" Version="1.0.0" />
  <RPFPortablePackageReference Include="Contoso.CrossPlatform" Version="1.0.0" />
</ItemGroup>
```

`Contoso.WpfOnly` and `Contoso.CrossPlatform` stand for your own packages.

## Keep code and XAML for one backend apart

Most of your code is shared. For the rest, use the `RPF_PORTABLE` symbol in C#:

```csharp
#if RPF_PORTABLE
    Title = "Running on the RPF portable runtime";
#else
    Title = "Running on Microsoft WPF";
#endif
```

To leave a whole file out of one build, put a condition on its item:

```xml
<ItemGroup>
  <Compile Remove="Interop/WindowsOnly.cs" Condition="'$(RPFEffectiveBackend)' == 'Portable'" />
  <Page Remove="Views/ChartView.xaml" Condition="'$(RPFEffectiveBackend)' == 'Portable'" />
</ItemGroup>
```

`RPFEffectiveBackend` holds the backend in use, even when the SDK chose it.

> [!WARNING]
> **Watch out: some XAML builds on one backend only.** The portable XAML compiler accepts a fixed list of elements and attributes. XAML that builds on `WindowsWpf` can stop on `Portable` with `RPF1001`. Create those elements in C#, or keep that file in the `WindowsWpf` build.

## Check which backend you built

Build once and read the property:

```sh
dotnet msbuild -getProperty:RPFEffectiveBackend
dotnet msbuild -getProperty:RPFEffectiveBackend -p:RPFBackend=WindowsWpf
```

Each command prints `Portable` or `WindowsWpf`.

## Fix common switching problems

| Message | Cause | Fix |
| --- | --- | --- |
| `RPF0003` | `RPFBackend` has a value other than `Portable` or `WindowsWpf`. | Correct the value. |
| `NETSDK1136` or `RPF0006` | `WindowsWpf` with a target framework that does not end in `-windows`. The .NET SDK usually stops first, with `NETSDK1136`. | Add the target framework condition shown above. |
| `RPF0007`, `RPF0010` | A Linux option is on in a `WindowsWpf` build. | Put a condition on the option: `Condition="'$(RPFBackend)' != 'WindowsWpf'"`. |
| `RPF0011` | A `WindowsWpf` build references a portable library, or a portable publish uses a setting it cannot support. | Switch every project together. See [troubleshooting](troubleshooting.md). |
| `RPF1001` | The portable XAML compiler does not accept an element or attribute. | Create it in C#. |

## Go deeper

### How it works

The SDK computes `RPFEffectiveBackend` first. [How the SDK picks a backend](backends-and-platforms.md#how-the-sdk-picks-a-backend) gives the rules. Then it rewrites the project for that backend.

| Step | `WindowsWpf` | `Portable` with `UseWPF` |
| --- | --- | --- |
| `UseWPF` | Stays `true`, so Microsoft's WPF build runs. | Set to `false`, so Microsoft's WPF build does not run. |
| Target framework | Unchanged. | The `-windows` ending is removed. The original is kept in `RPFOriginalTargetFramework`. |
| Packages | `RPF.Reactive`, plus your `RPFWindowsPackageReference` items. | The RPF UI packages, plus your `RPFPortablePackageReference` items. An app also gets the drawing and window packages. |
| XAML | Compiled to BAML by Microsoft's build. | Compiled to C# by `RPF.Xaml.Compiler`, into `obj/rpf-xaml/`. |
| Symbols | None added. | `RPF_PORTABLE`. |

Both sets of libraries use the same assembly names, such as `PresentationFramework`. That is why the same source compiles against either one.

### Why a command-line value reaches every project

MSBuild treats a `-p:` value as a global property. It passes global properties to each project a build references. A value written in one project file is a local property and goes nowhere else. `Directory.Build.props` works because every project under that folder imports it.

### Why the target framework matters for packages

A `Portable` build removes `-windows` before packages are chosen. So a `Portable` app picks a library's `net11.0` files, and a `WindowsWpf` app picks its `net11.0-windows` files. A library that ships both can serve both backends from one package.

### Exceptions and edge cases

- An editor on Windows reads a `-windows` project as `WindowsWpf` for its own design-time build, even when you set `Portable`. Your `dotnet build` is not affected.
- A condition on an item or a target can read `RPFEffectiveBackend`. A `PropertyGroup` in your project file runs before the SDK sets it. In a `PropertyGroup`, test `RPFBackend`. It holds only a value you set earlier: on the command line, in `Directory.Build.props` or higher up in the file.
- In a portable build, your own conditions see `UseWPF` as `false` and the target framework without `-windows`.
- MSBuild compares `RPFBackend` without regard to letter case.

### Source

- `src/RPF.Sdk/Sdk/Sdk.targets`
- `samples/OperationsDashboard/OperationsDashboard.App/OperationsDashboard.App.csproj`, an app and a control library that build both ways

## See also

- [Backends and platforms](backends-and-platforms.md)
- [Project options](project-options.md)
- [Migrate a WPF app](migrate-a-wpf-app.md)
- [Precompiled WPF assemblies](../platform/precompiled-wpf-assemblies.md)
