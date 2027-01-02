# Precompiled WPF assemblies

[Docs](../README.md) > [Platforms](README.md) > Precompiled WPF assemblies

**In one line:** the `Portable` backend can load some compiled WPF control libraries without rebuilding them.

You may depend on a control library that someone else built for Microsoft's WPF, and have only its DLL file. This page calls that a **precompiled WPF library**. RPF can load some of them as they are, but this is an advanced feature that works only in part.

> [!TIP]
> **Rebuild from source if you can.** Use the RPF SDK. Change its project to `RPF.Sdk/VERSION`, where `VERSION` is the package version you installed. See [Migrate a WPF app](../getting-started/migrate-a-wpf-app.md).

> [!IMPORTANT]
> **Limit: only part of WPF behavior is supported.** A library can load and still look or act differently.

## Use a library you cannot rebuild

Reference the file as usual. You add nothing for RPF: the SDK already includes the two support packages in portable executables.

```xml
<ItemGroup>
  <Reference Include="Vendor.Controls">
    <HintPath>lib/Vendor.Controls.dll</HintPath>
  </Reference>
</ItemGroup>
```

Then use the control from C#. Test every feature of it that you need.

## How RPF makes it load

A compiled library asks for the Microsoft assemblies it was built against, such as `PresentationFramework` and `WindowsBase`. It asks by **assembly identity**, which is the name, version and public key together. RPF answers with its own assemblies that carry the same identity.

| Part | Package | What it does |
| --- | --- | --- |
| Matching identities | RPF framework packages | RPF assemblies use the same names, version and public key as WPF, so references bind to them. |
| Compatibility host | `RPF.Wpf.Compatibility` | Loads your app and its libraries in an isolated load context that uses the RPF assemblies. |
| Compiled resources | `RPF.Baml` | Reads BAML, the compiled form of XAML inside a WPF library. |

An **assembly load context** is a .NET feature that controls which file answers each assembly reference.

The portable startup code enters the compatibility host before it creates your application. The library file itself is not changed. The RPF assemblies are signed with publicly available key data. They are not signed or supplied by Microsoft.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Start(["Portable startup code"]):::model
    Host(["Compatibility host"]):::model
    Library(["Compiled WPF library"]):::neutral
    Assemblies(["RPF assemblies with WPF names"]):::model
    Baml(["RPF.Baml reads its BAML"]):::model
    Control(["Control on screen"]):::view
    Start --> Host
    Host -->|"loads"| Library
    Library -->|"references bind to"| Assemblies
    Library -->|"InitializeComponent"| Baml
    Baml --> Control
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Start an app through the host yourself

Normal apps do not need this. Use it only when you write your own `Main` method.

```csharp
#if RPF_PORTABLE
return await RPF.Wpf.Compatibility.WpfCompatibilityHost.RunAsync(
    Path.Combine(AppContext.BaseDirectory, "Vendor.App.dll"),
    "Vendor.App.Program",
    "Start");
#endif
```

The entry method must be static and take no arguments. It returns `void`, `int`, `Task`, `Task<int>`, `ValueTask` or `ValueTask<int>`.

The application's `.deps.json` file and dependencies must sit with it.

## Load compiled resources

`InitializeComponent` in a compiled control asks for its BAML. RPF's `BamlComponentLoader` answers. The portable startup code installs it.

The loader supports part of the BAML format. A record that it does not support throws `NotSupportedException`.

## Limits

- Only part of the BAML format is supported.
- A library that calls Windows functions, or uses Windows handles, works only where those calls work. See [Windows interop](interop.md).
- A library that uses a member RPF has not completed can fail.
- Code that the library's own build marks as Windows-only still produces analyzer warnings.
- You cannot publish a portable app with Native AOT, trimming or single-file output. See [Native AOT and trimming](native-aot-and-trimming.md).
- Windows Forms controls are not supported.

Check the license of any library before you ship it on another system.

## Go deeper

### How it works

The host creates a `CompatibilityLoadContext` for your application's folder and loads the application into it.

1. `ReactiveUI.Primitives` assemblies come from the default context.
2. WPF names and `RPF.*` assemblies are taken from the application folder first.
3. Other references are resolved from the `.deps.json` file.
4. The entry method runs.

A macOS app is a bundle that holds the RPF assemblies only. There the host loads the application into the default context. A reference to another version of a bundled assembly still resolves, because the host then looks for the name alone.

`RPF.Baml` reads each compiled resource record by record and builds the objects.

### Exceptions and edge cases

| Condition | Exception |
| --- | --- |
| The entry type is missing | `TypeLoadException`. |
| The entry method is missing | `MissingMethodException`. |
| The entry method has another return type | `InvalidOperationException`. |
| A portable runtime assembly is missing | `FileNotFoundException`. |
| A BAML record or version is not supported | `NotSupportedException`. |
| The BAML data is damaged | `InvalidDataException`. |

### Extend or replace it

`Launch` and `LaunchAsync` take an `Assembly` instead of a path. `Run` is for entry methods that return `void` or `int`.

### Source

- `src/RPF.Wpf.Compatibility/WpfCompatibilityHost.cs`
- `src/RPF.Wpf.Compatibility/CompatibilityLoadContext.cs`
- `src/RPF.Baml/BamlDocumentReader.cs`
- `src/RPF.Baml/BamlComponentLoader.cs`

## See also

- [Architecture](architecture.md)
- [Windows](windows.md)
