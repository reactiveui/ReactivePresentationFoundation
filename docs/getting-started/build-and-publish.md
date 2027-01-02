# Build and publish

[Docs](../README.md) > [Getting started](README.md) > Build and publish

**In one line:** build to run your app as you work, and publish to copy it to other computers.

Building turns your code into a program. Publishing collects everything the program needs into a folder you can copy to another computer.

## Build and run

Run these in your project folder:

```sh
dotnet build
dotnet run
```

`dotnet build` creates the program. `dotnet run` builds it if needed, then starts it.

## Publish for one system

A runtime identifier (RID) is a short name for an operating system and processor type. Pass it with `-r`:

```sh
dotnet publish -c Release -r linux-x64 --self-contained false
```

> [!IMPORTANT]
> **Limit: some publish settings fail.** A `Portable` app cannot yet be published trimmed, as Native AOT or as a single file. ReadyToRun fails too. The publish stops with `RPF0011`. See [the settings that fail](#turn-off-the-settings-that-fail).

`-c Release` builds the optimized version. The files appear in `bin/Release/net11.0/linux-x64/publish/`. The middle folder names depend on your target framework and RID.

| Computer | RID |
| --- | --- |
| Windows, Intel or AMD processor | `win-x64` |
| Windows, Arm processor | `win-arm64` |
| Linux, Intel or AMD processor | `linux-x64` |
| Linux, Arm processor | `linux-arm64` |
| Mac with an Intel processor | `osx-x64` |
| Mac with Apple silicon | `osx-arm64` |

Publish once for each system you support. Test each result on that system.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Publish(["dotnet publish -r RID"]):::neutral -->|"win-x64, win-arm64"| Windows(["HelloRpf.exe, libraries, Windows native files"]):::neutral
    Publish -->|"linux-x64, linux-arm64"| Linux(["HelloRpf, libraries, Linux native files"]):::neutral
    Publish -->|"osx-x64, osx-arm64"| Mac(["Publish on a Mac: an app bundle and an installer"]):::neutral
    Runtime([".NET runtime"]):::model -.->|"self-contained only"| Windows
    Runtime -.->|"self-contained only"| Linux
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Publish a macOS app on a Mac. The result is an app bundle and an installer, and both always contain the .NET runtime. See [macOS](../platform/macos.md#publish-the-app).

## Copy the app to another computer

Copy the whole `publish` folder, not only the program file. The program needs the files beside it. Run `HelloRpf.exe` on Windows or `./HelloRpf` on Linux.

## Choose whether to include .NET

| Setting | What the user needs | Size |
| --- | --- | --- |
| `--self-contained false` (framework-dependent) | The .NET runtime already installed. | Smaller |
| `--self-contained true` (self-contained) | Nothing extra from .NET. | Larger |

```sh
dotnet publish -c Release -r win-x64 --self-contained true
```

Both are normal choices. Pick self-contained when you do not know what the user has installed. Pick framework-dependent when you control the computers and keep .NET updated on them.

> [!NOTE]
> **Publish again to get security fixes.** A self-contained app gets .NET fixes no other way.

> [!WARNING]
> **Watch out: system libraries are not included.** Neither choice includes system libraries or fonts. A Linux computer still needs the items in [Set up Linux](linux-setup.md).

A framework-dependent app that uses Microsoft's WPF also needs the .NET Windows Desktop runtime.

## Choose the backend when you publish

For a project that targets `net11.0-windows`, a `win-` RID picks Microsoft's WPF. To publish the `Portable` [backend](backends-and-platforms.md) for Windows instead, say so:

```sh
dotnet publish -c Release -r win-x64 -p:RPFBackend=Portable
```

A project that targets plain `net11.0` always uses the portable backend. [Backends and platforms](backends-and-platforms.md) lists every case.

## Turn off the settings that fail

These are the publish settings that fail:

| Setting | What it turns on |
| --- | --- |
| `PublishTrimmed` | [Trimming](../platform/native-aot-and-trimming.md). |
| `PublishAot` | [Native AOT](../platform/native-aot-and-trimming.md). |
| `PublishReadyToRun` | Compiling some code early, so the app starts faster. |
| `PublishSingleFile` | Packing the app into one file. |

## Go deeper

### How it works

A `Portable` publish with a RID puts these files in one folder:

| Files | What they are |
| --- | --- |
| `HelloRpf` or `HelloRpf.exe` | The program that starts .NET. |
| `HelloRpf.dll`, `.deps.json`, `.runtimeconfig.json`, `.pdb` | Your code and how to load it. The `.dll` holds the code from your XAML. |
| `PresentationFramework.dll`, `PresentationCore.dll`, `WindowsBase.dll`, `System.Xaml.dll` | RPF's own copies, with the WPF file names. |
| `PresentationFramework.Aero2.dll`, `PresentationFramework.Fluent.dll` and other themes | The built-in looks. |
| `UIAutomation*.dll`, `ReachFramework.dll`, `System.Printing.dll` | Accessibility and printing. |
| `RPF.*.dll` | Window, drawing, media and reactive code. |
| `ReactiveUI.Primitives*.dll`, `SkiaSharp.dll`, `HarfBuzzSharp.dll`, `Tmds.DBus.Protocol.dll` | Libraries RPF uses. |
| `libSkiaSharp` and `libHarfBuzzSharp` | Native drawing and text libraries for your RID. |
| `System.Windows.Extensions.dll` | The one approved copy that `RPF.System.Xaml` ships. |
| Folders such as `de` or `ja` | Translated text. |
| `licenses/optional-native/` | License files, when you add external engines. |

- The Linux window packages ship on every RID. They only run on Linux.
- A self-contained publish adds the .NET runtime files.
- A framework-dependent `Portable` app needs only the .NET runtime, on Windows too.
- A publish with no RID keeps native files for several systems under `runtimes/<rid>/native/`.

### Exceptions and edge cases

| Code | When the publish or build stops |
| --- | --- |
| `RPF0011` | `PublishSingleFile`, `PublishAot`, `PublishTrimmed` or `PublishReadyToRun` is `true`. |
| `RPF0011` | The publish list does not hold exactly one approved `System.Windows.Extensions.dll`. |
| `RPF0100` to `RPF0108` | External native files are set up wrongly. |

See [Troubleshooting](troubleshooting.md) for each fix.

### Performance

- `RPFCompileXaml` runs on every build that is not a design-time build. It declares no inputs or outputs.
- It rewrites every generated file, so the C# compiler then runs again too.
- Because `PublishReadyToRun` fails, the .NET runtime compiles RPF code while the app runs.

### Extend or replace it

**Keep native debug symbols.** A `Release` publish of a `Portable` app leaves out native debug symbol files (`.pdb`). Keep them with this property:

```xml
<PropertyGroup>
  <RPFIncludeNativeDebugSymbols>true</RPFIncludeNativeDebugSymbols>
</PropertyGroup>
```

**Add external native engines.** The web browser needs the Servo engine, which RPF packages do not contain. You supply the files and the SDK copies them into your output.

```xml
<PropertyGroup>
  <RPFOptionalNativeAssetsRoot>$(MSBuildProjectDirectory)/engines</RPFOptionalNativeAssetsRoot>
  <RPFOptionalNativeNoticesRoot>$(MSBuildProjectDirectory)/engine-licenses</RPFOptionalNativeNoticesRoot>
  <RPFStageServoEngine>true</RPFStageServoEngine>
</PropertyGroup>
```

- Put the engine in a folder named after the RID, such as `engines/linux-x64/libservo_capi.so`.
- Put the engine's license files in the notices folder. The build copies them to `licenses/optional-native`.
- Publish with an explicit RID.

[Project options](project-options.md) lists the items for extra files.

### Differences from WPF

WPF apps can publish as a single file or with ReadyToRun. `Portable` apps cannot.

### Source

- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Sdk/Sdk/DesktopNativeAssets.targets`
- `src/RPF.System.Xaml/buildTransitive/RPF.System.Xaml.targets`

## See also

- [Set up Linux](linux-setup.md)
- [Target frameworks](target-frameworks.md)
- [Native AOT and trimming](../platform/native-aot-and-trimming.md)
- [Troubleshooting](troubleshooting.md)
