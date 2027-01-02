# Native AOT and trimming

[Docs](../README.md) > [Platforms](README.md) > Native AOT and trimming

**In one line:** portable apps cannot use trimming or Native AOT yet, so publish them the usual way.

> [!IMPORTANT]
> **Limit: no Native AOT or trimming for portable apps.** Single-file and ReadyToRun publishing do not work either. The publish stops with error `RPF0011`.

## Publish an app that works

A portable app publishes normally as long as these four properties are off:

```xml
<PropertyGroup>
  <PublishAot>false</PublishAot>
  <PublishTrimmed>false</PublishTrimmed>
  <PublishSingleFile>false</PublishSingleFile>
  <PublishReadyToRun>false</PublishReadyToRun>
</PropertyGroup>
```

Then publish as usual. See [Build and publish](../getting-started/build-and-publish.md).

```sh
dotnet publish -c Release -r linux-x64 --self-contained
```

The `--self-contained` option puts the .NET runtime in the output, so your users do not have to install it. You get a folder of many files, not a single program file.

## What the four settings are

Each one is a way to make a published app smaller, simpler to copy or quicker to start.

| Setting | What it does |
| --- | --- |
| Native AOT (ahead-of-time compilation) | Turns your whole app into machine code when you publish, instead of while it runs. |
| Trimming | Leaves out code that your app never uses, so the output is smaller. |
| Single file | Packs the app into one file that is easy to copy. |
| ReadyToRun | Turns some of your code into machine code in advance, so the app starts sooner. |

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Publish(["dotnet publish"]):::neutral
    Check(["AOT, trimming, single file or ReadyToRun on?"]):::neutral
    Stop(["Publish stops: RPF0011"]):::warn
    Output(["Publish output"]):::model
    Publish --> Check
    Check -->|"yes"| Stop
    Check -->|"no"| Output
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef warn fill:#FDE7E4,stroke:#C98A82,color:#410E0B
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Fix RPF0011

You may get this error without setting anything yourself, because a tool or a shared build file can turn one of the properties on. Set that property to `false` in your app project.

Switching to `WindowsWpf` does not help, because Microsoft's WPF does not support trimming or Native AOT either.

## How RPF is preparing for it

The main obstacle is **reflection**, which means looking up types and their members by name while the app runs. Trimming and Native AOT cannot always tell which code such a lookup needs, so they may leave it out. RPF is replacing reflection with code that is written when you build.

| Feature | Effect |
| --- | --- |
| XAML compiled to C# | Your XAML pages become C# code when you build. |
| Reactive members | `ObserveX()` members are generated code. They use no reflection. |
| Registration generator | A [source generator](../reactive/packages.md) records types that RPF must find at run time. It comes with the packages. |
| [Compiled bindings](../data/compiled-bindings.md) | Bindings that the build checks and writes as direct C# calls. |

These features do not make your app ready to publish with Native AOT. `RPF0011` still applies.

To test your app without reflection lookups, turn off the [reflection fallback switches](../getting-started/project-options.md#run-time-switches), such as `RPF.ReflectionFallbackEnabled`.

## Read the generator messages

The registration generator can report these messages when you build. You do not need to act on them to publish today.

| Code | Meaning |
| --- | --- |
| `RPFAOT001` | The generator cannot name a type, such as a private nested type. |
| `RPFAOT002` | A `ref struct` cannot be converted through a [type converter](../fundamentals/xaml.md). |
| `RPFAOT003` | An enum serializer cannot be discovered automatically. |
| `RPFAOT004` | A type cannot be registered as an array element. |

## Limits

- There is no setting that turns this check off.
- Some RPF features still use reflection, such as a normal `{Binding}` and loading XAML text at run time.

## Go deeper

### How it works

The check is an MSBuild target in the `RPF.System.Xaml` package, `RPFValidateExtensionsPublish`. It runs after the publish file list is computed and before the output is written. It raises `RPF0011` when `PublishSingleFile`, `PublishAot`, `PublishTrimmed` or `PublishReadyToRun` is `true`.

The same package checks which `Microsoft.Extensions` assemblies your app ends up with. It checks them after restore, at compile time and on publish.

The registration generator in `RPF.Aot.Generators` writes code that registers your types at startup. RPF code can then find them without searching by name.

### Exceptions and edge cases

| Condition | Result |
| --- | --- |
| You build with `msbuild.exe` instead of the `dotnet` command | `RPF0011`, because the check needs `dotnet` MSBuild. |
| A macOS app builds with the default settings | No error. The macOS SDK sets `PublishTrimmed`, but its `LinkMode` of `None` keeps every assembly whole. The SDK also turns the trim analyzer off, so the build shows no trim warnings. Set `EnableTrimAnalyzer` to `true` to see them. |
| A macOS app sets `LinkMode` to `SdkOnly` or `Full` | `RPF0011`, because those modes trim. |
| The package's build checker is missing | `RPF0011`. Restore the package again. |
| A `WindowsWpf` project references `RPF.System.Xaml` | Do not. The package is for portable apps. |

The four `RPFAOT` messages have `Info` severity, so they do not fail a build.

### Extend or replace it

The SDK adds the Aero2 and Fluent themes as trimmer roots when you turn on trimming or Native AOT. The publish still stops today.

### Differences from WPF

Microsoft's WPF also does not support trimming or Native AOT. Portable RPF blocks single-file and ReadyToRun publishing as well.

### Source

- `src/RPF.System.Xaml/buildTransitive/RPF.System.Xaml.targets`
- `src/RPF.Aot.Generators/RuntimeRegistrationGenerator.cs`
- `src/RPF.WindowsBase/RuntimeTypeRegistry.cs`
- `src/RPF.Sdk/Sdk/Sdk.targets`

## See also

- [Build and publish](../getting-started/build-and-publish.md)
- [Compiled bindings](../data/compiled-bindings.md)
- [Architecture](architecture.md)
