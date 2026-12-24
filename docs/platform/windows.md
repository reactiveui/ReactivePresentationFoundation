# Windows

[Docs](../README.md) > [Platforms](README.md) > Windows

**In one line:** on Windows your app can use either backend, and some APIs work only here.

| Backend | When to use it |
| --- | --- |
| `WindowsWpf` | The default for a `-windows` target on Windows. Use it when you need full Windows behavior. |
| `Portable` | Use it to check how your app behaves on Linux and macOS. |

## Start a Windows app

Replace `VERSION` with the package version you installed.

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

On Windows this project uses `WindowsWpf`.

## Choose the backend

Set the `RPFBackend` property. The values are `Portable` and `WindowsWpf`. Letter case does not matter.

```sh
dotnet run -p:RPFBackend=Portable
dotnet run -p:RPFBackend=WindowsWpf
```

> [!NOTE]
> **`WindowsWpf` needs a `-windows` target.** Without one, the build stops with `NETSDK1136` from the .NET SDK.

> [!WARNING]
> **Watch out: the designer can differ from your app.** The Visual Studio designer uses Microsoft's WPF for a `-windows` project, even when you ask for `Portable`.

## Write code for one backend

Portable builds define the `RPF_PORTABLE` symbol. Use it only for code that calls something one backend does not have. Keep everything else shared.

```csharp
public static string BackendName =>
#if RPF_PORTABLE
    "Portable";
#else
    "Windows WPF";
#endif
```

## What the portable backend uses on Windows

The portable backend does not go through Microsoft's WPF. It calls these Windows services itself.

| Feature | Windows service used |
| --- | --- |
| Windows and input | Win32 windows and messages. |
| Clipboard and drag and drop | OLE (the Windows object sharing system). |
| Screen readers | Windows UI Automation. See [Accessibility](accessibility.md). |
| Typing in Asian languages | IMM32. See [Text input and IME](text-input-and-ime.md). |
| Pen and touch | Windows pointer messages. |
| System colors, fonts and sizes | Windows system settings. See [System settings](system-settings.md). |

The portable code for these services is newer than Microsoft's WPF. Test your app on a real Windows computer before you ship it on this backend.

## APIs that only fully work on Windows

A few WPF APIs are wrappers around something that only Windows has. Your code still compiles on other systems, but these members do less there, or throw.

| API | What it is | Elsewhere |
| --- | --- | --- |
| `HwndSource`, `WindowInteropHelper` | Give you the [window handle](interop.md) (`HWND`). | The handle is not a Windows handle. Do not pass it to Windows functions. |
| `HwndHost` | Puts a native window inside your UI. | Your code must build a child that suits that system. |
| `WindowsFormsHost` | Puts a Windows Forms control inside your UI, as a bridge for old controls. | Not part of RPF: only `WindowsWpf` has it. The portable backend warns `RPF0002` if `UseWindowsForms` is on. |
| `D3DImage` | Shows a [Direct3D](interop.md) surface. | `SetBackBuffer` throws `PlatformNotSupportedException`. |
| `WebBrowser.Document`, `ObjectForScripting` | [COM](interop.md) access to the web page. | Throw `NotSupportedException` on the portable backend. |

Several of these are bridges to older technology. [Windows interop](interop.md) lists more of them and says which to avoid in new work.

## Keep Windows code in one place

Hide Windows-only work behind an interface. Then only one small class knows about Windows, and the rest of your app runs anywhere.

```csharp
public interface IWindowFlasher
{
    void Flash(Window window);
}

public sealed class NullWindowFlasher : IWindowFlasher
{
    public void Flash(Window window)
    {
    }
}
```

1. Put the Windows implementation in a separate project that only Windows builds reference.
2. Give your view model the interface, not the Windows type.
3. Pass in the Windows implementation on Windows, and `NullWindowFlasher` elsewhere.

> [!WARNING]
> **Watch out: `RPF_PORTABLE` does not mean "not Windows".** The portable backend also runs on Windows. `RPF_PORTABLE` chooses at build time, and `OperatingSystem.IsWindows()` chooses at run time.

## Go deeper

### How it works

The SDK picks the backend while MSBuild loads your project.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    set{"Is RPFBackend set?"}:::model
    set -->|"yes"| use(["Use that value"]):::view
    set -->|"no"| target{"Does the target end in -windows?"}:::neutral
    target -->|"no"| portable(["Portable"]):::view
    target -->|"yes"| rid{"Is a runtime identifier set?"}:::neutral
    rid -->|"yes"| win{"Does it start with win-?"}:::neutral
    rid -->|"no"| host{"Are you building on Windows?"}:::neutral
    win -->|"yes"| wpf(["WindowsWpf"]):::view
    win -->|"no"| portable
    host -->|"yes"| wpf
    host -->|"no"| portable
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

A design-time build of a `-windows` project on Windows always uses `WindowsWpf`.

### Exceptions and edge cases

| Code | Kind | Cause |
| --- | --- | --- |
| `RPF0002` | Warning | `UseWindowsForms` is on with `Portable`. |
| `RPF0003` | Error | `RPFBackend` is not `WindowsWpf` or `Portable`. |
| `RPF0004` | Message | A reminder that portable compatibility is incomplete. It is expected. |
| `RPF0006` | Error | `WindowsWpf` without a `-windows` target framework. The .NET SDK usually stops first, with `NETSDK1136`. |
| `RPF0007` | Error | `RPFEnableLinuxDbus` without `Portable`. |
| `RPF0010` | Error | `RPFEnableLinuxAtSpi` without `Portable`. |

### Differences from WPF

- On `Portable`, `SetBackBuffer` on a `D3DImage` throws.
- `WebBrowser.Document` and `ObjectForScripting` throw `NotSupportedException`.
- `WindowsFormsHost` is missing.
- Portable input methods use IMM32 unless you turn on Text Services Framework.

### Source

- `src/RPF.Sdk/Sdk/Sdk.props`
- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Platform/Platforms/windows/`

## See also

- [Linux](linux.md)
- [macOS](macos.md)
- [Windows interop](interop.md)
- [Project options](../getting-started/project-options.md)
