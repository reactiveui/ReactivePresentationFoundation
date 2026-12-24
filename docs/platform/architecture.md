# Architecture

[Docs](../README.md) > [Platforms](README.md) > Architecture

**In one line:** RPF is built as a stack of layers, and this page lists what each one does.

RPF has a layered design, which means it is split into parts that each do one job. Your code talks to the top layer, and the bottom layer talks to the operating system. You do not need this page to write an app, but it helps when you want to know which package does what.

> [!IMPORTANT]
> **Limit: RPF is a development preview.** The WPF API shape is present, but some behavior is partial. Each feature page lists its limits.

## The layers, from top to bottom

| Layer | What it does |
| --- | --- |
| XAML compiler | Turns your XAML files into C# when you build. |
| WPF-shaped assemblies | The controls, layout, data binding and events, under the usual `System.Windows` namespaces. |
| Rendering | Draws the UI with the [Skia](../graphics/rendering.md) graphics library. |
| Platform | Opens windows and reads input from the operating system. |
| Optional providers | Add web pages, media and 3D. |

![The layers of a portable RPF app from top to bottom: your app, the WPF-shaped assemblies, rendering, the platform layer, and then Windows, Linux or macOS.](../images/platform/portable-layer-stack.jpg)

## See what each backend supplies

| Backend | What supplies the layers | Where it runs |
| --- | --- | --- |
| `WindowsWpf` | Microsoft's WPF and its XAML compiler. | Windows. |
| `Portable` | The RPF packages and compiler. | Windows, Linux and macOS. |

The SDK (`ReactiveUI.RPF.Sdk`) picks the backend from the `RPFBackend` property and adds the right references. See [Backends and platforms](../getting-started/backends-and-platforms.md).

## Write code that works on both backends

You write your app once, because both backends use the same namespaces, such as `System.Windows.Controls`. Where the two really do differ, you can test the `RPF_PORTABLE` symbol, which only portable builds define.

```csharp
#if RPF_PORTABLE
using RPF.Presentation;
#endif
```

`RPF.Reactive` is one set of source built twice: against the portable assemblies and against Microsoft's WPF. So `ObserveX()` members work on both.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    App(["Your app source"]):::vm
    Reactive(["RPF.Reactive source"]):::model
    Windows(["WindowsWpf build"]):::neutral
    Portable(["Portable build, defines RPF_PORTABLE"]):::neutral
    Wpf(["Microsoft's WPF"]):::model
    Rpf(["RPF packages"]):::model
    App --> Windows
    App --> Portable
    Reactive --> Windows
    Reactive --> Portable
    Windows --> Wpf
    Portable --> Rpf
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Packages the SDK adds for you

The SDK adds these packages to portable apps, so you do not list them yourself. A library project gets only the framework packages. An executable project also gets the platform and provider packages, because it has to open windows.

| Package | What it does | Added |
| --- | --- | --- |
| `RPF.WindowsBase.Canonical` | Dependency properties, dispatcher and basic types (the `WindowsBase` assembly). | Always. |
| `RPF.WindowsBase.Facade` | A package with no code of its own, for older references. | Always. |
| `RPF.PresentationFramework` | Application, windows, controls, layout and binding. | Always. |
| `RPF.PresentationFramework.Aero` | The Aero theme. | Always. |
| `RPF.PresentationFramework.Aero2` | The default theme. | Always. |
| `RPF.PresentationFramework.AeroLite` | The AeroLite theme. | Always. |
| `RPF.PresentationFramework.Classic` | The Classic theme, used for high contrast. | Always. |
| `RPF.PresentationFramework.Fluent` | The Fluent theme with light and dark. | Always. |
| `RPF.PresentationFramework.Luna` | The Windows XP theme. | Always. |
| `RPF.PresentationFramework.Royale` | The Media Center theme. | Always. |
| `RPF.System.Xaml` | XAML types (`System.Xaml`). | Always. |
| `RPF.Input.Manipulations` | [Manipulation and inertia](touch-stylus-and-manipulation.md) processors. | Always. |
| `RPF.UIAutomationTypes` | Shared [UI Automation](accessibility.md) types. | Always. |
| `RPF.UIAutomationProvider` | Interfaces that describe controls to assistive tools. | Always. |
| `RPF.UIAutomationClient` | Reads the automation tree from code. | Always. |
| `RPF.ReachFramework` | [XPS](../documents/fixed-documents-and-xps.md) document types. XPS is little used now. | Always. |
| `RPF.System.Printing` | Printing types. | Always. |
| `RPF.Reactive` | `ObserveX()` members and UI thread scheduling. | Both backends. |
| `RPF.Wpf.Skia` | Draws visuals and measures text with Skia. | Executables. |
| `RPF.Platform` | Windows, input and frames, including Windows and macOS. | Executables. |
| `RPF.Platform.Linux` | Linux windows, input and clipboard. | Executables. |
| `RPF.Wpf.Compatibility` | Runs compiled WPF libraries in an isolated load context. | Executables. |
| `RPF.Baml` | Reads compiled WPF resources. | Executables. |
| `RPF.Media` | Audio and video through FFmpeg. | Executables, unless `RPFEnableMedia` is `false`. |
| `RPF.Viewport` | Draws `Viewport3D`. | Executables, unless `RPFEnableViewport3D` is `false`. |
| `RPF.Browser.Servo` | Connects `WebBrowser` to Servo. | Executables, unless `RPFEnableWebBrowser` is `false`. |
| `RPF.Linux.DBus` | [D-Bus](linux.md) support. | When `RPFEnableLinuxDbus` is `true`. |
| `RPF.Linux.AtSpi` | Linux screen reader support. | When `RPFEnableLinuxAtSpi` is `true`. |
| `RPF.Native` | Managed geometry helpers. | When `RPFIncludeNativeGeometry` is `true`. |

The Aero, AeroLite, Classic, Luna and Royale themes copy the looks of older Windows versions. RPF ships them because WPF does. For a modern look, use [Fluent](system-settings.md). Classic is still used for high contrast.

## Packages that arrive as dependencies

You may see these in your build output. NuGet brings them in because another package needs them.

| Package | What it does |
| --- | --- |
| `RPF.PresentationCore` | Visuals, drawing types and input. |
| `RPF.PresentationUI` | Shared style resources. |
| `RPF.WindowsBase` | Forwards old `RPF.WindowsBase` type references. Comes with the facade package. |
| `RPF.Core` | Reactive property storage. |
| `RPF.Gpu` | Draws with the graphics processor through Vulkan, Direct3D 12 or Metal. |
| `RPF.Platform.Input` | Input data shared by the window layers. |
| `RPF.Wayland` | The Linux [Wayland](linux.md) protocol client. |
| `RPF.Accessibility` | A copy of the automation tree for screen reader bridges. Comes with `RPF.Linux.AtSpi`. |

## Optional packages you add yourself

| Package | What it does |
| --- | --- |
| `RPF.Ribbon` | Ribbon support types in `System.Windows.Controls.Ribbon`. |
| `RPF.Reactive.Ribbon` | `ObserveX()` members for the ribbon. |
| `RPF.Reactive.Themes.Aero` | `ObserveX()` members for the Aero theme. |
| `RPF.Reactive.Themes.Aero2` | The same for Aero2. |
| `RPF.Reactive.Themes.AeroLite` | The same for AeroLite. |
| `RPF.Reactive.Themes.Classic` | The same for Classic. |
| `RPF.Reactive.Themes.Luna` | The same for Luna. |
| `RPF.Reactive.Themes.Royale` | The same for Royale. |
| `RPF.Rendering` | Drawing contracts that do not depend on one graphics library. |
| `RPF.Rendering.Skia` | A Skia implementation of those contracts. |

## Build tools

| Name | What it does |
| --- | --- |
| `ReactiveUI.RPF.Sdk` | The project SDK you name in your project file. |
| `RPF.Xaml.Compiler` | Turns XAML into C#. The SDK runs it for you. |

A registration generator ships inside `RPF.WindowsBase.Canonical`. It prepares for [Native AOT](native-aot-and-trimming.md), which portable apps cannot use yet.

## What happens when a portable app starts

1. The build compiles each XAML page to C#.
2. The compiler writes the startup code for your `Application` class.
3. The startup code enters the compatibility host, so compiled WPF libraries can load.
4. RPF sets up the window layer for the operating system.
5. RPF sets up the enabled providers.
6. Your application runs.

## Go deeper

### How it works

The WPF-shaped assemblies do not call the operating system for drawing or windows themselves. They call service objects, and the platform layer installs them at startup. `PlatformWpfBootstrap.Initialize` sets these:

| Service | Installed implementation |
| --- | --- |
| Text measuring | `SkiaTextMeasurer` |
| Image decoding and PNG encoding | `SkiaImageDecoder` |
| Drawing a visual to a bitmap | `SkiaVisualRasterizer` |
| Clipboard | `PlatformClipboardBackend` |
| Window hosting | `PresentationRuntime.HostFactory` |
| System sizes and fonts | `PlatformMetricsSource`, unless you set your own |

Windows and macOS get their window layer from `PlatformBootstrap`. Linux gets it from `RPF.Platform.Linux`.

### Extend or replace it

Set your own objects on `RPF.Presentation.PresentationRuntime` to replace system metrics, colors, high contrast or the web engine. Set `Clipboard.Backend` to replace the clipboard.

### Source

- `src/RPF.Platform/PlatformWpfBootstrap.cs`
- `src/RPF.Platform/PlatformBootstrap.cs`
- `src/RPF.PresentationFramework/PresentationRuntime.cs`
- `src/RPF.Xaml.Compiler/Compiler.cs`

## See also

- [Precompiled WPF assemblies](precompiled-wpf-assemblies.md)
- [Reactive packages](../reactive/packages.md)
