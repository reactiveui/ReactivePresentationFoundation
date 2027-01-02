# Project options

[Docs](../README.md) > [Getting started](README.md) > Project options

**In one line:** this page lists every setting the RPF SDK reads, so you can see what is available in one place.

MSBuild is the build tool inside the .NET SDK. An MSBuild property is a named setting in a project file. Set a property in a `PropertyGroup`, or pass it on the command line with `-p:Name=Value`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    kind{"What kind of setting is it?"}:::neutral
    property(["Property: PropertyGroup, or -p:Name=Value"]):::view
    item(["Item: ItemGroup in the project file"]):::view
    switch(["Run-time switch: RuntimeHostConfigurationOption item"]):::vm
    variable(["Environment variable: set in the operating system"]):::vm
    build(["Read by the build: MSBuild and the SDK"]):::view
    app(["Read by the running app"]):::vm
    kind -->|"property"| property
    kind -->|"item"| item
    kind -->|"run-time switch"| switch
    kind -->|"environment variable"| variable
    property --> build
    item --> build
    switch --> app
    variable --> app
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Start with these four

Most apps set only these.

```xml
<Project Sdk="RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

| Property | What it does |
| --- | --- |
| `OutputType` | `WinExe` or `Exe` makes an app. `Library` makes a control library. |
| `TargetFramework` | Picks the .NET version. A `-windows` ending also affects the backend. |
| `UseWPF` | Set it to `true` to build XAML and add the UI packages. |
| `ImplicitUsings` | Set it to `enable` in every portable app. It adds the common `using` lines. |

Replace `VERSION` with your `RPF.Sdk` package version.

> [!IMPORTANT]
> **Limit: a portable app needs `ImplicitUsings`.** The startup code that the SDK adds does not build without it.

## Choose a backend and features

In these tables, "portable app" means a `Portable` build with `UseWPF` set to `true` and `OutputType` set to `Exe` or `WinExe`.

| Property | Default | Values | What it does |
| --- | --- | --- | --- |
| `RPFBackend` | Chosen by the SDK | `Portable`, `WindowsWpf` | Picks what runs and draws the app. See [backends and platforms](backends-and-platforms.md). |
| `RPFEnableMedia` | `true` | `true`, `false` | Adds audio and video support to a portable app. |
| `RPFEnableViewport3D` | `true` | `true`, `false` | Adds 3D drawing with `Viewport3D` to a portable app. |
| `RPFEnableWebBrowser` | `true` | `true`, `false` | Adds `WebBrowser` support to a portable app. The [engine](../platform/web-browser-engine.md) is separate. |
| `RPFUseMacTargetFramework` | `true` for a portable app that a Mac builds with no `RuntimeIdentifier` or an `osx-` one | `true`, `false` | Builds the app for `net10.0-macos` or `net11.0-macos`, which hold the [macOS](../platform/macos.md) window code. `false` keeps the target framework you wrote, and the app cannot open a window on macOS. |
| `RPFEnableLinuxDbus` | Off | `true` | Adds Linux D-Bus messaging between programs. Works for apps and libraries. |
| `RPFEnableLinuxAtSpi` | Off | `true` | Adds Linux screen reader support. Works for apps and libraries. |

Set a media, 3D or browser option to `false` to leave that feature out and make the app smaller.

> [!NOTE]
> **Linux options need `Portable`.** On `WindowsWpf` they stop the build with `RPF0007` or `RPF0010`.

> [!WARNING]
> **Watch out: screen reader support does not start by itself.** Your code must start it with `AtSpiBridgeWatcher.WatchAsync` or `AtSpiBridge.StartAsync`. See [accessibility](../platform/accessibility.md).

## Use the standard .NET properties the SDK reads

These are ordinary .NET properties. The SDK gives some of them an extra meaning.

| Property | Default | Values | What it does in RPF |
| --- | --- | --- | --- |
| `TargetFramework`, `TargetFrameworks` | None | `net10.0`, `net11.0`, each also with `-windows` or `-macos` | A `-windows` ending makes `WindowsWpf` the default on Windows. On a Mac the SDK adds `-macos` for an app. |
| `RuntimeIdentifier` | Not set | Such as `win-x64`, `linux-arm64`, `osx-arm64` | Picks the operating system and processor. A `win-` value keeps `WindowsWpf` for a `-windows` target. |
| `ApplicationId` | `rpf.` and the project name, for a macOS app | Such as `com.example.app` | The bundle identifier of a macOS app. Set your own before you ship. |
| `SupportedOSPlatformVersion` | `12.0` for `net10.0-macos`, `14.0` for `net11.0-macos` | A macOS version | The oldest macOS the app runs on. |
| `ApplicationIcon` | The RPF icon, for apps | Path to an `.ico` file | The icon of your program file. |
| `EnableDefaultItems` | `true` | `true`, `false` | Finds your XAML files for you. |
| `EnableDefaultApplicationDefinition` | `true` | `true`, `false` | Treats `App.xaml` in the project folder as the application file. |
| `EnableDefaultPageItems` | `true` | `true`, `false` | Treats the other `.xaml` files as pages. |
| `EnableWindowsTargeting` | `true`, set by the SDK | `true`, `false` | Lets Linux and macOS build `-windows` projects. |
| `UseWindowsForms` | Not set | `true`, `false` | On a portable build it gives warning `RPF0002`. Windows Forms needs `WindowsWpf`. |
| `ManagePackageVersionsCentrally` | Not set | `true`, `false` | Central package versions work. Your own `PackageVersion` entry wins over the SDK's version. |
| `PublishTrimmed`, `PublishAot`, `PublishReadyToRun`, `PublishSingleFile` | Off | `true`, `false` | A portable publish stops with `RPF0011` if any is on. |

## Test which backend is compiling

A compilation symbol is a name that `#if` can test. Portable builds that set `UseWPF` define the symbol `RPF_PORTABLE`. [Write code for one backend](backends-and-platforms.md#write-code-for-one-backend) shows how to use it.

> [!WARNING]
> **Watch out: `RPF_PLATFORM_LINUX` does not mean Linux.** The SDK defines it in every portable app, on every operating system. Test `OperatingSystem.IsLinux()` in code instead.

## Check which packages the SDK adds

You do not list these yourself. The SDK adds them with its own version.

| Project | Packages added |
| --- | --- |
| Portable app or library with `UseWPF` | `RPF.PresentationFramework` and its theme packages, `RPF.Reactive`, `RPF.System.Xaml`, `RPF.WindowsBase.Canonical`, `RPF.WindowsBase.Facade`, `RPF.Input.Manipulations`, `RPF.UIAutomationProvider`, `RPF.UIAutomationTypes` |
| Portable app also | `RPF.Wpf.Skia`, `RPF.Platform`, `RPF.Platform.Linux`, `RPF.Wpf.Compatibility`, `RPF.Baml` |
| Portable app, when the option is on | `RPF.Media`, `RPF.Viewport`, `RPF.Browser.Servo` |
| Portable app or library, when the option is on | `RPF.Linux.DBus`, `RPF.Linux.AtSpi` |
| `WindowsWpf` app or library | `RPF.Reactive` |

The [theme](../fundamentals/themes.md) packages are Aero, Aero2, AeroLite, Classic, Luna, Royale and Fluent.

> [!TIP]
> **Choose Fluent for a new look.** Classic, Luna and Royale copy the looks of old Windows versions.

## Add the other packages yourself

Some packages are not added automatically. Give each one the same version as the SDK.

| Package | Add it for |
| --- | --- |
| `RPF.Ribbon` | The [Ribbon](../controls/ribbon.md) control. |
| `RPF.Reactive.Ribbon` | Observables for the Ribbon control. |
| `RPF.Reactive.Themes.Aero`, `.Aero2`, `.AeroLite`, `.Classic`, `.Luna`, `.Royale` | Observables for types in a theme package. |

```xml
<ItemGroup>
  <PackageReference Include="RPF.Ribbon" Version="VERSION" />
</ItemGroup>
```

## Go deeper

Most projects never need the settings below.

### Every other RPF property

| Property | Default | Values | What it does |
| --- | --- | --- | --- |
| `RPFVersion` | The SDK's version | A package version | Sets the version of the RPF packages the SDK adds. Leave it alone to keep versions matched. |
| `RPFIncludeNativeGeometry` | Off | `true` | Adds the `RPF.Native` geometry package to a portable app. |
| `RPFIncludeNativeDebugSymbols` | Off | `true` | Keeps native `.pdb` files in a portable `Release` publish. |
| `RPFCompilerPath` | `tools/net10.0/RPF.Xaml.Compiler.dll` in the SDK package | Path to a `.dll` | Uses another XAML compiler. A missing file gives `RPF0005`. |
| `RPFGeneratedDirectory` | `obj/rpf-xaml/<configuration>/<framework>` | Folder path | Where the compiler writes the C# it makes from XAML. |
| `RPFOptionalNativeAssetsRoot` | Not set | Folder path | A folder of native engine files, with one subfolder for each runtime identifier. |
| `RPFOptionalNativeNoticesRoot` | Not set | Folder path | A folder of license and notice files for those engines. It is required with the assets root. |
| `RPFStageServoEngine` | Off | `true` | Copies the Servo web engine from the assets root. |

A [runtime identifier](build-and-publish.md) looks like `linux-x64`. The last five settings work only for portable apps.

### Every item

An item is a list entry in a project file.

| Item | Extra values | What it does |
| --- | --- | --- |
| `ApplicationDefinition` | `Link` | The application XAML file. |
| `Page` | `Link` sets the resource path | A XAML file to compile. Use `Remove` and `Update` as usual. |
| `SplashScreen` | None | A [picture shown while a portable app starts](../fundamentals/application.md#show-a-picture-while-the-app-starts). Only the first item is shown. It closes when the first window loads. |
| `RPFPortablePackageReference` | `Version`, `VersionOverride` | A package added to portable builds only. |
| `RPFWindowsPackageReference` | `Version`, `VersionOverride` | A package added to `WindowsWpf` builds only. |
| `RPFOptionalNativeDependency` | None | A native file copied into the app folder. |
| `RPFOptionalNativeTreeFile` | `DestinationPath` (required) | A native file copied into a subfolder of the app folder. |
| `RuntimeHostConfigurationOption` | `Value`, `Trim` | A standard .NET item that sets a run-time switch. |

```xml
<ItemGroup>
  <RPFWindowsPackageReference Include="Contoso.WindowsOnly" Version="1.0.0" />
  <RPFOptionalNativeTreeFile Include="engines/linux-x64/plugins/libplugin.so"
                             DestinationPath="plugins/libplugin.so"
                             Condition="'$(RuntimeIdentifier)' == 'linux-x64'" />
</ItemGroup>
```

`Contoso.WindowsOnly` stands for your own package. The native file items also need `RPFOptionalNativeAssetsRoot` and `RPFOptionalNativeNoticesRoot`.

> [!WARNING]
> **Watch out: the two package items add, they do not replace.** If the same package is also a plain `PackageReference`, remove that line or give it a `Condition`.

> [!IMPORTANT]
> **Limit: `DestinationPath` accepts few characters.** Each part can use only English letters, digits, `_`, `-` and single dots. A space or a `+` stops the build with `RPF0107`, so `libstdc++.so` cannot be a tree file. Two paths that differ only in letter case count as the same file and give `RPF0108`.

To add XAML from outside the project folder, list it yourself and give it a `Link`:

```xml
<ItemGroup>
  <Page Include="../Shared/Views/AboutView.xaml" Link="Views/AboutView.xaml" />
</ItemGroup>
```

### Values the SDK works out

Read these in your own MSBuild conditions. Do not set them.

| Name | Meaning |
| --- | --- |
| `RPFEffectiveBackend` | The backend in use: `Portable` or `WindowsWpf`. |
| `RPFPortableWpf` | `true` for a portable build with `UseWPF`. |
| `RPFUseWpf` | The `UseWPF` value you set. |
| `RPFWindowsTarget` | Whether your target framework ends in `-windows`. |
| `RPFOriginalTargetFramework` | Your target framework before the SDK removed `-windows`. |

> [!WARNING]
> **Watch out: conditions see changed values.** In a portable build the SDK sets `UseWPF` to `false` and removes `-windows` from the target framework. On a Mac it adds `-macos` for an app and sets `OutputType` to `Exe`. Test `RPFEffectiveBackend` in an `ItemGroup` or a target instead. A `PropertyGroup` in your project file runs too early to see it.

### Run-time switches

A run-time switch is a named on or off setting that the app reads while it runs. Set one in your project file:

```xml
<ItemGroup>
  <RuntimeHostConfigurationOption Include="RPF.Platform.UseTextServicesFramework" Value="true" />
</ItemGroup>
```

| Switch | Default | What it does |
| --- | --- | --- |
| `RPF.TextFormatterFontFallbackEnabled` | `true` | Uses other fonts for characters the chosen font lacks, in `TextFormatter` text. |
| `RPF.Platform.UseTextServicesFramework` | `false` | Uses Windows Text Services for [text input](../platform/text-input-and-ime.md) in portable Windows apps. |

The next switches control reflection, which is finding types and members by name while the app runs. Each defaults to `true`. Set one to `false` to make RPF use only the types you register. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

| Area | Switches |
| --- | --- |
| Binding and data | `RPF.ReflectionFallbackEnabled`, `RPF.CollectionViewReflectionFallbackEnabled`, `RPF.DataGridEnumDynamicCodeFallbackEnabled` |
| Effects | `RPF.ShaderEffectReflectionFallbackEnabled` |
| XAML reading | `RPF.XamlAttributeTypeNameReflectionFallbackEnabled`, `RPF.XamlCollectionMethodReflectionFallbackEnabled`, `RPF.XamlCollectionSchemaReflectionFallbackEnabled`, `RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled`, `RPF.XamlDictionaryEntryReflectionFallbackEnabled`, `RPF.XamlPrivateAccessReflectionFallbackEnabled`, `RPF.XamlSchemaMemberReflectionFallbackEnabled`, `RPF.XamlValueConverterReflectionFallbackEnabled`, `RPF.XamlArrayDynamicCodeFallbackEnabled`, `RPF.XamlSchemaDynamicCodeFallbackEnabled` |
| XAML writing | `RPF.ValueSerializerReflectionFallbackEnabled`, `RPF.XamlShouldSerializeReflectionFallbackEnabled`, `RPF.XamlWriterAttributeReflectionFallbackEnabled` |

RPF also reads these WPF switches, with the meaning WPF gives them:

- `Switch.System.Windows.Appearance.DisableFluentThemeWindowBackdrop`
- `Switch.System.Windows.Data.Binding.IListIndexerHidesCustomIndexer`
- `Switch.System.Windows.Diagnostics.AllowChangesDuringVisualTreeChanged`
- `Switch.System.Windows.DisableXpsPackageBoundaryRestriction`
- `Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock`
- `Switch.System.Windows.Net.DoNotApplyZoneCheckForDefaultCredentials`
- `Switch.MS.Internal.UseSha1AsDefaultHashAlgorithmForDigitalSignatures`

### Environment variables

An environment variable is a named value the operating system gives to a program when it starts.

| Variable | Values | What it does |
| --- | --- | --- |
| `RPF_DESKTOP_FILE_ID` | A file name, such as `myapp.desktop` | Names your app's `.desktop` file on [Linux](../platform/linux.md), for taskbar progress and jump lists. Without it RPF uses the file the desktop launched, then the program name. |
| `CUPS_SERVER` | A socket path, or `host:port` | Picks the print server on Linux and macOS. |
| `DBUS_SYSTEM_BUS_ADDRESS` | A D-Bus address | Picks the system D-Bus. Without it RPF uses `/run/dbus/system_bus_socket`. |
| `RPF_RENDERER` | `cpu`, `gpu` | `cpu` skips the graphics card. `gpu` also accepts a software graphics driver. See [rendering](../graphics/rendering.md). |
| `RPF_SERVO_ENGINE_PATH` | An absolute file path | Names the Servo [web engine](../platform/web-browser-engine.md) library to load. A path that does not exist throws `InvalidOperationException`. |
| `RPF_SERVO_DIAGNOSTICS` | `1` | Turns on the Servo engine's logging. |

> [!WARNING]
> **Watch out: engine log text can come from web pages.** Turn `RPF_SERVO_DIAGNOSTICS` off in the app you ship.

### Build errors and warnings from the SDK

The SDK reports its own problems with codes that start with `RPF0`. The XAML compiler uses codes that start with `RPF1`. [Troubleshooting](troubleshooting.md) lists each code with its cause and fix.

### Source

- `src/RPF.Sdk/Sdk/Sdk.props`
- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Sdk/Sdk/DesktopNativeAssets.targets`

## See also

- [Backends and platforms](backends-and-platforms.md)
- [Build and publish](build-and-publish.md)
- [Troubleshooting](troubleshooting.md)
- [Install the SDK](installation.md)
