# macOS

[Docs](../README.md) > [Platforms](README.md) > macOS

**In one line:** your RPF app runs on macOS through the `Portable` backend, and support is early.

RPF has a macOS window layer built on AppKit, Apple's native UI framework. AppKit is part of Cocoa, Apple's set of frameworks for Mac apps.

> [!IMPORTANT]
> **Limit: macOS support is early.** Test everything on your own Mac before you rely on it.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    workload(["1. Install the macOS workload"]):::neutral
    write(["2. Write the project as on Windows"]):::neutral
    build(["3. Build on a Mac"]):::neutral
    target(["4. The RPF SDK selects the macOS target framework"]):::view
    bundle(["5. The build makes an app bundle"]):::neutral
    start(["6. The app starts on AppKit"]):::neutral
    workload --> write --> build --> target --> bundle --> start
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Set up a macOS project

1. Install the macOS workload. A **workload** is an extra set of .NET tools for one kind of app.

   ```sh
   dotnet workload install macos
   ```

   The workload needs Xcode, Apple's developer tools. Install it from the Mac App Store.

2. Write the project as you do for Windows. Replace `VERSION` with the package version you installed.

   ```xml
   <Project Sdk="RPF.Sdk/VERSION">
     <PropertyGroup>
       <OutputType>WinExe</OutputType>
       <TargetFramework>net10.0</TargetFramework>
       <UseWPF>true</UseWPF>
       <ImplicitUsings>enable</ImplicitUsings>
     </PropertyGroup>
   </Project>
   ```

3. Build and run on a Mac.

   ```sh
   dotnet run
   ```

On a Mac the SDK builds an app for `net10.0-macos` in place of `net10.0`, and for `net11.0-macos` in place of `net11.0`. The same project still builds for `net10.0` on Windows and Linux. You do not need a condition in the project.

The output is an **app bundle**, a folder with the extension `.app` that macOS treats as one program. It always contains the .NET runtime.

> [!WARNING]
> **Watch out: a plain `net10.0` build fails on macOS.** Only the macOS target frameworks hold the AppKit code. If you set `RPFUseMacTargetFramework` to `false`, the app throws `PlatformNotSupportedException` at startup.

A .NET 10 app needs macOS 12 or later. A .NET 11 app needs macOS 14 or later.

## Publish the app

Publish on a Mac.

```sh
dotnet publish -c Release -r osx-arm64
```

Use `osx-x64` for a Mac with an Intel processor. The command makes the app bundle and a `.pkg` installer. To make only the bundle, add `-p:CreatePackage=false`.

Each app has an identifier that macOS uses to tell apps apart. The SDK makes one from the project name. Set your own before you give the app to others.

```xml
<PropertyGroup>
  <ApplicationId>com.example.hellorpf</ApplicationId>
</PropertyGroup>
```

The build signs the bundle for your own Mac only. To give the app to other people, sign it with an Apple developer certificate and send it to Apple for notarization, which is Apple's check for harmful software. RPF has no extra step for this. The [.NET guide](https://learn.microsoft.com/dotnet/core/install/macos-notarization-issues) explains what users see without it.

## What the macOS layer contains

RPF uses the Mac's own services, so features such as copy and paste behave as Mac users expect.

| Feature | macOS service |
| --- | --- |
| Windows and input | AppKit windows and views. |
| [File dialogs](../controls/file-dialogs.md#macos-details) | `NSOpenPanel` for files and folders and `NSSavePanel` for saving. |
| Copy, paste and drag | The pasteboard. |
| Screen readers | NSAccessibility, which VoiceOver uses. |
| Typing in Asian languages | The macOS text input system. |
| Pen tablets | Tablet events with pressure and tilt. |
| Dock | Dock menu for jump lists, and Dock tile for taskbar progress. |
| Sound for media | AudioToolbox. |
| Colors and dark mode | The system colors, the accent color and the appearance. See [system settings](system-settings.md). |
| Printing | The print panel and the system print queue. |

## How macOS differs from Windows

- macOS has no touch screen. Trackpad touches are not reported as touch.
- macOS draws the pointer and picture during a drag. A cursor you set in `GiveFeedback` is ignored.
- `InputMethod` cannot open an input method or show its settings.
- Your code cannot stop a drag once it has started. If you cancel it, the drop is refused instead.

## Limits

- You must sign and notarize the app yourself before other people can open it without a warning.
- WPF APIs that need Windows do not work. See [Windows interop](interop.md).
- Screen reader support does not cover table columns and cells.

## Go deeper

### How it works

At startup `PlatformBootstrap.TryInitialize` picks the window layer. Away from Windows it takes the macOS path, which initializes `MacWpfBootstrap`.

The SDK selects the macOS target framework in `Sdk.targets`. It applies to applications on the `Portable` backend that a Mac builds for itself. See [project options](../getting-started/project-options.md).

The AppKit code is compiled only into the `net10.0-macos` and `net11.0-macos` files, under the `RPF_MACOS_BACKEND` symbol. `MacNativeWindowBackend` then drives AppKit for windows, input, menus and dialogs.

`MacWpfBootstrap` registers the file dialog service. Call it through `OpenFileDialog` or `SaveFileDialog` on the main thread. A window owner gets a sheet. Without an owner the panel blocks the app. See [macOS file dialog options and limits](../controls/file-dialogs.md#macos-details).

### Exceptions and edge cases

| Condition | Result |
| --- | --- |
| `RPFUseMacTargetFramework` is `false` and the app runs on macOS | `PlatformNotSupportedException` at startup. |
| A Mac builds with a runtime identifier for Windows or Linux | The target framework stays as written. |
| The project is a library | The target framework stays as written. An app for macOS can use it. |
| Your code uses a name that Apple also uses, such as `MediaPlayer` | The name means the WPF type. Apple's types need `extern alias macos;` in the source file, and then `using macos::AppKit;`. Write `-macos` in the target framework to use them without an alias. |
| A file has `CopyToOutputDirectory` | It lies beside the assemblies in the app, in the same subfolder. `AppContext.BaseDirectory` and `pack://siteoforigin:` find it. |
| The system is older than macOS 12, or macOS 14 for .NET 11 | macOS refuses to start the app. Set `SupportedOSPlatformVersion` to require a later version. |

### Differences from WPF

- There is no touch screen input.
- The system draws the drag picture, and `GiveFeedback` cursors are ignored.
- `copy` on the clipboard is ignored.

### Source

- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Platform/PlatformBootstrap.cs`
- `src/RPF.Platform/Platforms/macos/`
- `src/RPF.Platform/Platforms/macos-keys/`

## See also

- [Native dependencies](native-dependencies.md)
- [Accessibility](accessibility.md)
- [Getting started](../getting-started/README.md)
