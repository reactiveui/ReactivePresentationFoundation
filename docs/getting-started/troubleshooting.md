# Troubleshooting

[Docs](../README.md) > [Getting started](README.md) > Troubleshooting

**In one line:** look up a build error or startup problem to find its fix.

Find your error code or symptom below. Each one has a fix.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    start{"What kind of problem is it?"}:::model
    start -->|"SDK or package not found"| sdk(["Fix a missing SDK or package"]):::view
    start -->|"code RPF0002 to RPF0011, or RPF1001"| code(["Look up an RPF error code"]):::view
    start -->|"Unsupported element or property"| xaml(["XAML that the compiler rejects"]):::view
    start -->|"code RPF0100 to RPF0108"| native(["Look up a native engine file error"]):::view
    start -->|"editor cannot find a name"| name(["Make the editor find a named element"]):::view
    start -->|"app builds but fails when it runs"| run(["Fix startup problems"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Fix a missing SDK or package

### The build says it cannot resolve `RPF.Sdk`

NuGet cannot find the SDK package. Check these:

1. The version in the `Sdk` attribute or `global.json` is a version you have.
2. Your `NuGet.Config` lists the feed or folder that holds the packages.

See [Install the SDK](installation.md).

### `dotnet` says you must install or update .NET during a build

The portable XAML compiler needs the [.NET 10 runtime](installation.md#install-net). Install it beside your .NET SDK.

## Look up an RPF error code

| Code | Problem | Fix |
| --- | --- | --- |
| `RPF0002` (warning) | A portable build uses Windows Forms. | Remove `UseWindowsForms`, or keep that code in the Windows build. |
| `RPF0003` | `RPFBackend` has an unknown value. | Use `Portable` or `WindowsWpf`. |
| `RPF0004` (notice) | A reminder that RPF is a preview. | No action. It appears on every portable build. |
| `RPF0005` | The XAML compiler is missing. | Restore the SDK package again. Remove any `RPFCompilerPath` setting. |
| `RPF0006` | `WindowsWpf` was chosen without a Windows target. The .NET SDK usually stops first, with `NETSDK1136`. | Use a target such as `net11.0-windows`, or use `Portable`. |
| `RPF0007` | `RPFEnableLinuxDbus` is on without the portable backend. | Set `RPFBackend` to `Portable`, or turn the option off. |
| `RPF0010` | `RPFEnableLinuxAtSpi` is on without the portable backend. | Set `RPFBackend` to `Portable`, or turn the option off. |
| `RPF1001` | The XAML compiler cannot compile some XAML. | Go to the file and line in the message. See [XAML that the compiler rejects](#xaml-that-the-compiler-rejects). |
| `RPF0011` | A portable publish uses trimming, Native AOT, ReadyToRun or single-file output. | Turn off `PublishTrimmed`, `PublishAot`, `PublishReadyToRun` and `PublishSingleFile`. |
| `RPF0011` | A portable build runs inside Visual Studio. | Run `dotnet build` in a terminal. |
| `RPF0011` | A package brings a second `System.Windows.Extensions.dll`. | See [Competing provider](#rpf0011-names-a-competing-provider). |

### `RPF0011` names a "Competing provider"

RPF ships its own copy of `System.Windows.Extensions.dll`. Another package in your project brings a second copy. The build stops, even when both files are the same.

Find the package named in the message. Then exclude its compile and runtime files:

```xml
<PackageReference Include="System.Windows.Extensions" Version="VERSION" ExcludeAssets="compile;runtime" />
```

Replace `System.Windows.Extensions` and `VERSION` with the package and version named in the message.

| Other `RPF0011` message | Fix |
| --- | --- |
| `RPF.System.Xaml` "cannot enter a native WindowsWpf closure" | Remove the portable RPF package from your `WindowsWpf` build. |
| "The exact restored target is missing" | Run `dotnet restore` for the same target framework and RID. |

## XAML that the compiler rejects

The portable XAML compiler accepts a set list of elements, properties and events. Microsoft's WPF accepts more.

### "Unsupported element"

The message names an element, such as `Unsupported element 'ListView'`. The portable XAML compiler does not accept that tag yet.

Create that control in C# instead. Give a panel in your XAML a name, then add the control to it:

```xml
<StackPanel x:Name="Host" />
```

```csharp
using System.Windows.Controls;

Host.Children.Add(new ListView { ItemsSource = names });
```

Put this code in the window's constructor, after `InitializeComponent()`.

### "Unsupported property"

The compiler does not accept that attribute on the element. Delete it from the XAML. Give the element an `x:Name`, then set the property in C#.

The same message can name an event, such as `MouseDown`. Add the handler in C# with `+=`.

## Look up a native engine file error

These appear only when you add external native files, such as the browser engine.

| Code | Problem | Fix |
| --- | --- | --- |
| `RPF0100` | No supported runtime identifier. | Build with `-r` and a `win`, `linux` or `osx` RID ending in `x64` or `arm64`. |
| `RPF0101` | License and notice files are missing. | Set `RPFOptionalNativeNoticesRoot` to a folder that holds them. |
| `RPF0102` | The Servo engine file is missing. | Put it in the folder named after your RID. |
| `RPF0103` | A file in `RPFOptionalNativeDependency` is missing. | Correct the path. |
| `RPF0104` | `RPFStageServoEngine` is on without its needs. | Turn on `RPFEnableWebBrowser` and set `RPFOptionalNativeAssetsRoot`. |
| `RPF0105` | Tree files are listed without an assets root. | Set `RPFOptionalNativeAssetsRoot`. |
| `RPF0106` | A file in `RPFOptionalNativeTreeFile` is missing. | Correct the path. |
| `RPF0107` | A `DestinationPath` is not allowed. | Use a relative path with `/`. Each part takes only English letters, digits, `_`, `-` and single dots inside the name. |
| `RPF0108` | Two files would copy to the same place. | Give each file a different destination. |

## Make the editor find a named element

Your editor underlines a name such as `NameBox`, but you set `x:Name` in XAML. Run `dotnet build` once. The build creates the fields.

## Fix startup problems

### "No RPF window backend is available" or "macOS window backend" errors

On macOS, the app must be built for `net10.0-macos` or `net11.0-macos`. The SDK does this when a Mac builds the app. An app that Windows or Linux built for macOS cannot open a window. Build it on a Mac, and do not set `RPFUseMacTargetFramework` to `false`. See [Backends and platforms](backends-and-platforms.md).

### No window appears on Linux

RPF needs a Wayland session. Check that `echo $WAYLAND_DISPLAY` prints a value. See [Set up Linux](linux-setup.md).

### "No requested font variant is installed"

Install the DejaVu or Liberation fonts, or set `RPF_FONT_PATH`. See [Set up Linux](linux-setup.md).

### Text shows as boxes

No installed font has those characters. Install the Noto fonts, then restart the app.

### Keys do not type text on Linux

Install `libxkbcommon`.

### Audio or video fails to open

Install FFmpeg 6.1 to 9 and the PulseAudio library. See [Set up Linux](linux-setup.md).

### The web browser control fails to load

The Servo engine is not part of the RPF packages. Supply it and set `RPF_SERVO_ENGINE_PATH` to its full path.

### A third-party WPF control fails to load

It can depend on Windows or on parts of WPF that RPF does not have. If you have the library's source code, rebuild it with the RPF SDK. See [Migrate a WPF app](migrate-a-wpf-app.md).

## Compare behavior with Microsoft's WPF

RPF is a preview.

> [!TIP]
> **Compare with Microsoft's WPF.** Run the same project with it on Windows. This needs a Windows target such as `net11.0-windows`.

```sh
dotnet run -p:RPFBackend=WindowsWpf
```

If only the portable build differs, report it with a small project that shows the difference.

## Go deeper

### How it works

Each code comes from one of three places. The numbers that are not listed here are not used.

| Codes | Raised by | When |
| --- | --- | --- |
| `RPF0002`, `0003`, `0004`, `0006`, `0007`, `0010` | `RPFValidateCompatibility` in `Sdk.targets` | Before the build prepares |
| `RPF0005` | `RPFCompileXaml` in `Sdk.targets` | Before the C# compiler |
| `RPF1001` | The XAML compiler | While it compiles your pages |
| `RPF0011` | `RPF.System.Xaml.targets` and its build task | Restore results, references, `.deps.json` and publish |
| `RPF0100` to `RPF0108` | `DesktopNativeAssets.targets` | Before the build and before publish |

The XAML compiler reports `file(line,column): error RPF1001: message`. MSBuild then adds error `MSB3073` for the failed command.

Codes that start with `RPFAOT` are information messages from a source generator. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

### Exceptions and edge cases

**Other `RPF1001` messages.**

| Message | Cause | Fix |
| --- | --- | --- |
| "Unsupported XML namespace" | An `xmlns` that is not the WPF, XAML or `clr-namespace:` kind. | Use one of those. |
| "Unsupported x:FieldModifier." and other `x:` names | The compiler does not accept that directive. | Remove it. |
| "Root requires x:Class." | A page has no class. | Add `x:Class`. |
| "x:Class must contain a namespace." | The class name is not `Namespace.Name`. | Add the namespace. |
| "Duplicate x:Class" | Two pages name the same class. | Rename one. |
| "Duplicate logical page path" | Two pages have the same resource path. | Set a different `Link`. |
| "Link must be an application-relative resource path" | A `Link` is rooted or holds `?`, `#` or `:`. | Use a relative path. |
| An XML parser message | The file is not well-formed XML. | Fix the tag at that line. |

**Startup messages.**

| Exception and message | Cause | Fix |
| --- | --- | --- |
| `PlatformNotSupportedException`, "The macOS window backend ships in the net10.0-macos and net11.0-macos builds" | An app built for macOS without the `-macos` target. | Build the app on a Mac. |
| `PlatformNotSupportedException`, "No RPF window backend is available" | A system other than Windows, macOS or Linux. | Run on a supported system. |
| `SocketException` | Linux, with no Wayland compositor at the socket. | Start a Wayland session. |
| `WaylandProtocolException`, "XDG_RUNTIME_DIR must be an absolute path" | `XDG_RUNTIME_DIR` is unset or relative. | Set it, or give `WAYLAND_DISPLAY` a full path. |
| `InvalidOperationException`, "The generated desktop application is already running." | `RunPortable()` was called twice at once. | Call it once. |
| `FileNotFoundException`, "The portable WPF runtime dependency is missing." | An RPF `.dll` is not beside the app. | Copy the whole output folder. |

### Source

- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Sdk/Sdk/DesktopNativeAssets.targets`
- `src/RPF.System.Xaml/buildTransitive/RPF.System.Xaml.targets`
- `src/RPF.Xaml.Compiler/XamlSyntax.cs`
- `src/RPF.Xaml.Compiler/CompilerInputs.cs`
- `src/RPF.Platform/PlatformBootstrap.cs`

## See also

- [Project options](project-options.md)
- [Editors and designers](editors-and-designers.md)
- [Install the SDK](installation.md)
