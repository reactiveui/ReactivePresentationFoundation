# Backends and platforms

[Docs](../README.md) > [Getting started](README.md) > Backends and platforms

**In one line:** a backend is the engine that runs and draws your app, and you can choose it.

RPF has two backends. Your XAML and C# are the same for both.

## Compare the two backends

| Backend | What draws the app | Where it runs |
| --- | --- | --- |
| `WindowsWpf` | Microsoft's WPF | Windows |
| `Portable` | RPF's own runtime, with Skia | Windows, Linux (Wayland), macOS (Cocoa) |

`Portable` draws with [Skia](../graphics/rendering.md). It opens windows through [Wayland](../platform/linux.md) on Linux and Cocoa on macOS. Cocoa is the window system of macOS.

> [!TIP]
> **Pick `Portable` for a new app.** It lets your app run on all three systems, and a plain `net11.0` project uses it.

For an existing WPF app that runs only on Windows, keep `WindowsWpf` until you have tested it on `Portable`. Also keep `WindowsWpf` if you need WPF behavior that `Portable` does not match yet.

> [!IMPORTANT]
> **Limit: window systems.** Linux windows need Wayland, and X11 is not supported. A macOS app must be built on a Mac with the .NET macOS workload. An app that Windows or Linux builds for an `osx-` [runtime identifier](build-and-publish.md) (RID) stops at startup.

## Choose a backend yourself

The SDK chooses for you. To choose, pass the `RPFBackend` property:

```sh
dotnet run -p:RPFBackend=Portable
```

Or set it in the project file:

```xml
<PropertyGroup>
  <RPFBackend>Portable</RPFBackend>
</PropertyGroup>
```

The names are `Portable` and `WindowsWpf`.

`WindowsWpf` also needs a target framework that ends in `-windows`. A plain `net11.0` project needs a [target framework condition](switch-between-wpf-and-portable.md#make-one-project-build-both-ways), with `RPFBackend` set above it.

[Switch between WPF and Portable](switch-between-wpf-and-portable.md) shows how to make one project build both ways and how to switch your libraries with it.

## How the SDK picks a backend

The choice depends on your [target framework](target-frameworks.md) and your RID. A Windows target framework ends in `-windows`.

When you do not set `RPFBackend`:

| Your build | Backend |
| --- | --- |
| Windows target, no RID, built on Windows | `WindowsWpf` |
| Windows target, `win-` RID | `WindowsWpf` |
| Windows target, Linux or macOS RID | `Portable` |
| Windows target, no RID, built on Linux or macOS | `Portable` |
| Plain target such as `net11.0` | `Portable` |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Set(["Is RPFBackend set?"]):::neutral -->|"No"| Target(["Windows target?"]):::neutral
    Set -->|"Yes"| Yours(["The backend you named"]):::vm
    Target -->|"No"| Portable(["Portable"]):::model
    Target -->|"Yes"| Rid(["Is a RID set?"]):::neutral
    Rid -->|"win- RID"| Wpf(["WindowsWpf"]):::model
    Rid -->|"Other RID"| Portable
    Rid -->|"No RID"| Host(["Building on Windows?"]):::neutral
    Host -->|"Yes"| Wpf
    Host -->|"No"| Portable
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

> [!WARNING]
> **Watch out: editors on Windows.** An editor reads a Windows-target project as `WindowsWpf`, even if you set `Portable`. This keeps the WPF designer working. Your `dotnet build` is not affected.

## Run on each operating system

| System | Target framework | Notes |
| --- | --- | --- |
| Windows | `net11.0` or `net11.0-windows` | Plain targets use RPF. Windows targets use Microsoft's WPF unless you choose `Portable`. |
| Linux | `net11.0` or `net11.0-windows` | Needs a Wayland session. See [Set up Linux](linux-setup.md). |
| macOS | `net11.0`, `net11.0-windows` or `net11.0-macos` | Needs the .NET macOS workload. On a Mac the SDK builds an app for `net11.0-macos`. See [macOS](../platform/macos.md). |

`net10.0` works the same way as `net11.0`.

A workload is an optional part of the .NET SDK. Install the macOS one with:

```sh
dotnet workload install macos
```

## Write code for one backend

Portable builds define the `RPF_PORTABLE` [compilation symbol](project-options.md#test-which-backend-is-compiling).

```csharp
public static string BackendName =>
#if RPF_PORTABLE
    "RPF portable runtime";
#else
    "Microsoft WPF";
#endif
```

Use the symbol only for code that cannot be shared.

> [!WARNING]
> **Watch out: `RPF_PORTABLE` does not mean "not Windows".** A portable build can run on Windows. Test the operating system with `OperatingSystem.IsWindows()`, `OperatingSystem.IsLinux()` or `OperatingSystem.IsMacOS()`.

## Keep Windows-only features apart

Some WPF features are Windows objects by design. The portable backend does not provide them as WPF does:

| Feature | What it is for |
| --- | --- |
| `HwndHost`, `HwndSource`, `WindowInteropHelper` | Working with Windows [window handles](../platform/interop.md) and messages. |
| `WindowsFormsHost` | Showing Windows Forms controls. |
| `D3DImage` | Showing Direct3D 9 drawing. |
| COM parts of `WebBrowser` | Reaching the page through Windows objects. |

Keep code that uses these in a Windows-only part of your app. Your view models, XAML and other controls can stay shared.

## Check the limits

- macOS support is less complete than Windows and Linux support. Test your app on a Mac.
- The portable backend does not yet match WPF in every behavior.

## Go deeper

### How it works

`Sdk.targets` computes `RPFEffectiveBackend`. The first rule that matches wins.

| Order | Condition | `RPFEffectiveBackend` |
| --- | --- | --- |
| 1 | A design-time build on Windows, with `UseWPF` and a `-windows` target | `WindowsWpf`, even when you set `Portable` |
| 2 | `RPFBackend` is set | Your value |
| 3 | A `-windows` target, with a `win-` RID, or with no RID on Windows | `WindowsWpf` |
| 4 | Anything else | `Portable` |

MSBuild compares these values without regard to case, so `portable` works too.

| With `WindowsWpf` | With `Portable` and `UseWPF` |
| --- | --- |
| `UseWPF` stays on, and Microsoft's XAML build runs. | `UseWPF` turns off, and the RPF XAML compiler runs. |
| The SDK adds `RPF.Reactive`. | The SDK adds the RPF runtime packages and defines `RPF_PORTABLE`. |
| Your `Main` comes from the WPF build. | Your `Main` comes from the RPF compiler. |

**Startup on each system.** A `Portable` app installs its window services before it creates your `Application`.

| System | What runs | What it installs |
| --- | --- | --- |
| Windows | [`PlatformBootstrap.TryInitialize`](../reference/rpf-core-and-platform.md) | Win32 windows, shell integration, internet settings, spell check, ActiveX and UI Automation. |
| macOS, `-macos` build | The same method | Cocoa windows, folder, message and print dialogs, cursors, shell integration and spell check. |
| macOS, other build | The same method | Nothing. It throws `PlatformNotSupportedException`. |
| Linux | [`LinuxWpfBootstrap.Initialize`](../reference/other-packages.md) | A Wayland window backend, desktop colors and shell integration. |

On every system the services also include Skia text and image handling and the clipboard.

**Finding Wayland.** RPF speaks the Wayland protocol in C#. It reads two environment variables:

1. `WAYLAND_DISPLAY` names the socket. When it is empty, RPF uses `wayland-0`.
2. An absolute `WAYLAND_DISPLAY` is the socket path itself.
3. Otherwise RPF joins `XDG_RUNTIME_DIR` and the name.

The connection opens at startup, when RPF asks for the screen scale.

**Graphics.** RPF tries the graphics card first and falls back to the CPU.

| System | Order |
| --- | --- |
| Windows | Direct3D 12, then Vulkan, then CPU |
| macOS | Metal, then Vulkan, then CPU |
| Linux | EGL with OpenGL ES, then Vulkan, then CPU |

Set `RPF_RENDERER` to `cpu` to skip the graphics card. Set it to `gpu` to also accept a software graphics driver.

### Exceptions and edge cases

| Exception | When |
| --- | --- |
| `PlatformNotSupportedException` | macOS, in an app built without the `-macos` target. That is an app built on another system, or one with [`RPFUseMacTargetFramework`](project-options.md) set to `false`. Also a system that is not Windows, macOS or Linux. |
| `System.Net.Sockets.SocketException` | Linux, and no Wayland socket answers. |
| `RPF.Wayland.WaylandProtocolException` | Linux, and `XDG_RUNTIME_DIR` is not an absolute path while the socket name is relative. |

### Differences from WPF

- Only `WindowsWpf` uses Microsoft's runtime. `Portable` ships its own `PresentationFramework.dll`, `PresentationCore.dll` and `WindowsBase.dll`.
- A design-time build can report a different backend from your command-line build.

### Source

- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Sdk/Sdk/WpfBootstrap.cs`
- `src/RPF.Platform/PlatformBootstrap.cs`
- `src/RPF.Platform.Linux/LinuxWpfBootstrap.cs`
- `src/RPF.Wayland/WaylandConnection.cs`
- `src/RPF.Gpu/GpuContextFactory.cs`

## See also

- [Target frameworks](target-frameworks.md)
- [Build and publish](build-and-publish.md)
- [Platforms](../platform/README.md)
