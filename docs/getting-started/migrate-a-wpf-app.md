# Migrate a WPF app

[Docs](../README.md) > [Getting started](README.md) > Migrate a WPF app

**In one line:** move a WPF project to RPF to run it on Linux and macOS too.

A WPF project can move to RPF by changing its SDK. Your XAML, code-behind and namespaces such as `System.Windows.Controls` stay the same.

RPF is a preview, so check your app on each operating system you plan to support.

> [!IMPORTANT]
> **Limit: not all WPF XAML compiles.** The portable XAML compiler accepts a set list of elements, properties and events. Your WPF XAML can use others. See [XAML that the compiler rejects](troubleshooting.md#xaml-that-the-compiler-rejects).

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Libraries(["Change SDK in libraries"]):::vm --> App(["Change SDK in the app"]):::vm
    App --> Same(["Check on WindowsWpf"]):::neutral
    Same --> Portable(["Try the Portable backend"]):::neutral
    Portable --> Depends(["Fix Windows-only code"]):::warn
    Depends --> Test(["Test on each system"]):::neutral
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef warn fill:#FDE7E4,stroke:#C98A82,color:#410E0B
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Change the SDK

A WPF project usually starts like this:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

Change the first line, and add `ImplicitUsings`:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

Replace `VERSION` with your `ReactiveUI.RPF.Sdk` package version. See [Install the SDK](installation.md) if the SDK is not found.

Keep `UseWPF`. Keep the `-windows` part of the target framework for now.

> [!IMPORTANT]
> **Limit: a portable app needs `ImplicitUsings`.** The startup code that the SDK adds does not build without it. The setting adds `using` lines such as `System.IO` to every file. If a name such as `Path` becomes ambiguous, write its full name.

## Run it both ways

RPF has two [backends](backends-and-platforms.md):

- `WindowsWpf` runs on Windows only.
- `Portable` runs on Windows, Linux and macOS.

On Windows, your project uses `WindowsWpf` unless you ask for something else. First check that it still behaves as before:

```sh
dotnet run
```

Then try the portable backend:

```sh
dotnet run -p:RPFBackend=Portable
```

On Linux, `dotnet run` picks the portable backend by itself. On macOS you also need a different target framework. See [Backends and platforms](backends-and-platforms.md).

## Check what depends on Windows

The portable backend cannot provide things that only Windows has. Look for these before you move to Linux or macOS:

| Look for | What to do |
| --- | --- |
| `HwndHost`, `HwndSource`, `WindowInteropHelper`, [window handles](../platform/interop.md) and Windows messages | Move the code into a Windows-only part of your app. |
| `WindowsFormsHost` and `UseWindowsForms` | Remove them or keep them in the Windows build only. |
| `D3DImage` | Use another way to show images for the portable build. |
| `WebBrowser.Document` and `ObjectForScripting` | Avoid them in shared code. They depend on Windows [COM](../platform/interop.md) objects. |
| `DllImport` or `LibraryImport` calls to Windows libraries | Guard them with `OperatingSystem.IsWindows()`. |
| NuGet packages that need Windows | Find a package that works on every system, or use it in the Windows build only. |

## Keep Windows code for Windows

Portable builds define the `RPF_PORTABLE` [compilation symbol](project-options.md#test-which-backend-is-compiling). Use it to leave out code that needs Microsoft's WPF:

```csharp
#if !RPF_PORTABLE
using System.Windows.Interop;
#endif
```

Use it only where you must. Most app code should be the same in both builds.

## Move control libraries

A control library is a project that holds controls for other projects to use. Change its SDK the same way:

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
  </PropertyGroup>
</Project>
```

A library gets the UI packages. The app that uses it gets the drawing and window packages.

> [!TIP]
> **Move your libraries first.** Then move the app.

## Use third-party controls

> [!WARNING]
> **Watch out: compiled WPF libraries.** A third-party control library built for WPF might not load in a portable build. It can use Windows features or parts of WPF that RPF does not have yet.

Follow this order:

1. Check whether the library offers source code. If it does, build it with the RPF SDK.
2. If it is only a compiled `.dll`, run the screens that use it on each system.
3. If it fails, replace it or keep it in the Windows build.

RPF can load some compiled WPF libraries, including their compiled XAML. This support is partial.

## Check the limits before you ship

- The portable backend does not yet behave like WPF in every case. Test the screens your users rely on.
- A `Portable` app cannot yet be published trimmed, as [Native AOT](../platform/native-aot-and-trimming.md) or as a single file. ReadyToRun fails too.
- The Ribbon control is not added by the SDK. Add the `RPF.Ribbon` package, with the same version as the SDK.

## Go deeper

### How it works

On the `Portable` backend, the SDK changes how your existing project builds:

| Your project | What the portable build does |
| --- | --- |
| `UseWPF` | Turns it off for Microsoft's targets and uses the RPF XAML compiler. |
| `net10.0-windows` | Builds as `net10.0`. |
| `App.xaml` in the project folder | Declares it as `ApplicationDefinition`. |
| Other `*.xaml` files | Declares them as `Page` items, unless default items are off. |
| `SplashScreen` items | Embeds each one and shows the first before your app is created. |

`Page` `Remove` and `Update` items in your project keep working.

[`SplashScreen`](../reference/windows-base.md) is shown by the generated startup code, and closes when the first window loads.

### Exceptions and edge cases

| What a WPF project has | What you see | Fix |
| --- | --- | --- |
| Code-behind with no base class | C# errors, because the members of `Window` are missing. | Write `: Window`, or the matching base class. |
| `x:FieldModifier` or `x:ClassModifier` | `RPF1001`, "Unsupported x:FieldModifier." | Remove the attribute. |
| `internal partial class` in code-behind | C# error about different access modifiers. | Make the class `public`. |
| Your own `Main` method | C# error `CS0017`, more than one entry point. | Remove it, or set `StartupObject`. |
| Two files linked to the same logical path | `RPF1001`, "Duplicate logical page path". | Give each a different `Link`. |

Named elements become `internal` fields, so other assemblies cannot reach them.

### Differences from WPF

- Your app assembly loads through [`WpfCompatibilityHost`](../reference/other-packages.md). It makes references to Microsoft's WPF names resolve to the RPF files.
- Types such as [`HwndHost`](../reference/presentation-framework-other-namespaces.md) and [`D3DImage`](../reference/presentation-core-other-namespaces.md) exist, but need Windows.
- A `UseWindowsForms` project builds with warning `RPF0002`.

### Source

- `src/RPF.Sdk/Sdk/Sdk.props`
- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Xaml.Compiler/Compiler.cs`
- `src/RPF.Xaml.Compiler/AttributeEmitter.cs`
- `src/RPF.Wpf.Compatibility/CompatibilityLoadContext.cs`

## See also

- [Backends and platforms](backends-and-platforms.md)
- [Target frameworks](target-frameworks.md)
- [Troubleshooting](troubleshooting.md)
