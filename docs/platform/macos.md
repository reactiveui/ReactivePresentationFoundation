# macOS

[Docs](../README.md) > [Platforms](README.md) > macOS

**In one line:** your RPF app runs on macOS through the `Portable` backend, and support is early.

RPF has a macOS window layer built on AppKit, Apple's native UI framework. AppKit is part of Cocoa, Apple's set of frameworks for Mac apps.

> [!IMPORTANT]
> **Limit: macOS support is early.** A complete, packaged Mac app may not work. Test everything on your own Mac before you rely on it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    workload(["1. Install the macOS workload"]):::neutral
    both{"Does the project also build for Windows?"}:::neutral
    single(["2. Target net10.0-macos or net11.0-macos"]):::view
    condition(["2. Choose the target framework with a condition"]):::view
    build(["3. Build on a Mac"]):::neutral
    start(["4. At startup, PlatformBootstrap takes the macOS path"]):::neutral
    init(["5. MacWpfBootstrap initializes"]):::neutral
    drive(["6. MacNativeWindowBackend drives AppKit"]):::neutral
    workload --> both
    both -->|"no"| single
    both -->|"yes"| condition
    single --> build
    condition --> build
    build --> start --> init --> drive
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Set up a macOS project

> [!WARNING]
> **Watch out: a plain `net10.0` app fails on macOS.** Only the `net10.0-macos` and `net11.0-macos` package files hold the AppKit code. A plain `net10.0` app with an `osx-arm64` runtime throws `PlatformNotSupportedException` at startup.

1. Install the macOS workload. A **workload** is an extra set of .NET tools for one kind of app.

   ```sh
   dotnet workload install macos
   ```

2. Target a macOS framework. Replace `VERSION` with the package version you installed.

   ```xml
   <Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
     <PropertyGroup>
       <OutputType>WinExe</OutputType>
       <TargetFramework>net10.0-macos</TargetFramework>
       <UseWPF>true</UseWPF>
       <ImplicitUsings>enable</ImplicitUsings>
     </PropertyGroup>
   </Project>
   ```

3. Build on a Mac.

The AppKit layer requires macOS 12 or later.

## Build for Windows and macOS from one project

Choose the target framework with a condition.

```xml
<PropertyGroup>
  <TargetFramework Condition="$([MSBuild]::IsOSPlatform('OSX'))">net10.0-macos</TargetFramework>
  <TargetFramework Condition="!$([MSBuild]::IsOSPlatform('OSX'))">net10.0</TargetFramework>
</PropertyGroup>
```

## What the macOS layer contains

RPF uses the Mac's own services, so features such as copy and paste behave as Mac users expect.

| Feature | macOS service |
| --- | --- |
| Windows and input | AppKit windows and views. |
| Copy, paste and drag | The pasteboard. |
| Screen readers | NSAccessibility, which VoiceOver uses. |
| Typing in Asian languages | The macOS text input system. |
| Pen tablets | Tablet events with pressure and tilt. |
| Dock | Dock menu for jump lists, and Dock tile for taskbar progress. |
| Sound for media | AudioToolbox. |

## How macOS differs from Windows

- macOS has no touch screen. Trackpad touches are not reported as touch.
- macOS draws the pointer and picture during a drag. A cursor you set in `GiveFeedback` is ignored.
- `InputMethod` cannot open an input method or show its settings.
- Your code cannot stop a drag once it has started. If you cancel it, the drop is refused instead.

## Limits

- RPF does not yet give you a finished way to build, sign and notarize an `.app` bundle.
- WPF APIs that need Windows do not work. See [Windows interop](interop.md).
- Screen reader support does not cover table columns and cells.

## Go deeper

### How it works

At startup `PlatformBootstrap.TryInitialize` picks the window layer. Away from Windows it takes the macOS path, which initializes `MacWpfBootstrap`.

That code is compiled only into the `net10.0-macos` and `net11.0-macos` files, under the `RPF_MACOS_BACKEND` symbol. `MacNativeWindowBackend` then drives AppKit for windows, input, menus and dialogs.

### Exceptions and edge cases

| Condition | Result |
| --- | --- |
| A plain `net10.0` or `net11.0` build runs on macOS | `PlatformNotSupportedException` at startup. |
| The system is older than macOS 12 | Not supported. The project sets 12.0 as the minimum. |

### Differences from WPF

- There is no touch screen input.
- The system draws the drag picture, and `GiveFeedback` cursors are ignored.
- `copy` on the clipboard is ignored.
- Dark mode does not follow the system.

### Source

- `src/RPF.Platform/PlatformBootstrap.cs`
- `src/RPF.Platform/Platforms/macos/`
- `src/RPF.Platform/Platforms/macos-keys/`

## See also

- [Native dependencies](native-dependencies.md)
- [Accessibility](accessibility.md)
- [Getting started](../getting-started/README.md)
