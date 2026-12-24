# Reactive packages

[Docs](../README.md) > [Reactive](README.md) > Packages

**In one line:** The reactive packages hold the `ObserveX()` methods, and most apps get them automatically.

Most apps need no extra setup. The `ReactiveUI.RPF.Sdk` package adds `RPF.Reactive` to a project that sets `UseWPF` to `true`.

```xml
<Project Sdk="ReactiveUI.RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

`VERSION` is the version of the RPF packages that you installed. See [Getting started](../getting-started/README.md).

> [!IMPORTANT]
> **Limit: no generated methods for your own controls.** Your controls and third-party controls have none. Use [`ObserveValue`](observe-properties.md) for their dependency properties.

## Find the package you need

| Package | Holds observables for | Added for you |
| --- | --- | --- |
| `RPF.Reactive` | The main WPF assemblies, plus `ObserveValue` and `ToRpfSequencer` | Yes |
| `RPF.Reactive.Ribbon` | The ribbon controls | No |
| `RPF.Reactive.Themes.Aero` | Types in the Aero theme | No |
| `RPF.Reactive.Themes.Aero2` | Types in the Aero2 theme | No |
| `RPF.Reactive.Themes.AeroLite` | Types in the AeroLite theme | No |
| `RPF.Reactive.Themes.Classic` | Types in the Classic theme | No |
| `RPF.Reactive.Themes.Luna` | Types in the Luna theme | No |
| `RPF.Reactive.Themes.Royale` | Types in the Royale theme | No |

The main WPF assemblies are `WindowsBase`, `PresentationCore`, `PresentationFramework`, `System.Xaml`, `ReachFramework`, `System.Printing` and `System.Windows.Input.Manipulations`.

`RPF.Reactive` also brings in [ReactiveUI.Primitives](observables-in-five-minutes.md), which holds `Subscribe` for lambdas and the operators.

## Add ribbon observables

A ribbon is the strip of tabbed buttons at the top of programs such as Microsoft Word. It has its own package, so apps without a ribbon do not carry it.

```xml
<ItemGroup>
  <PackageReference Include="RPF.Reactive.Ribbon" Version="VERSION" />
</ItemGroup>
```

```csharp
using System.Windows.Controls.Ribbon;

IObservable<bool> onTop = ribbon.ObserveShowQuickAccessToolBarOnTop();
```

## Add theme observables

Most new apps do not need these packages. The Aero, AeroLite, Classic, Luna and Royale themes copy the looks of older Windows versions. See [Themes](../fundamentals/themes.md).

Some [theme](../fundamentals/themes.md) assemblies have their own drawing types in the `Microsoft.Windows.Themes` namespace. You only need these packages to observe those types.

```xml
<ItemGroup>
  <PackageReference Include="RPF.Reactive.Themes.Classic" Version="VERSION" />
</ItemGroup>
```

```csharp
using Microsoft.Windows.Themes;

IObservable<ClassicBorderStyle> style = decorator.ObserveBorderStyle();
```

Here `decorator` is a `ClassicBorderDecorator`.

> [!WARNING]
> **Watch out: theme type names clash.** The theme assemblies use some of the same type names. Add only the package for the theme assembly that your app references.

There is no observable package for the Fluent theme. See [Themes](../fundamentals/themes.md).

## Go deeper

### How it works

A source generator is a tool that writes C# code during a build. RPF runs one while it builds each reactive package. The generator reads the public properties and events of the WPF assemblies and writes the `ObserveX()` methods.

The methods are C# extension members. An extension member adds a method to a type without changing that type. That is why you need the `using` line for the namespace.

An extension class is a static class that holds extension members. The generator writes one for each type, such as `TextBoxObservables`.

Your project does not run the generator. The methods are already compiled into the packages.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    subgraph Build["When RPF builds its packages"]
        Wpf(["WPF assemblies"]):::model
        Generator(["Source generator"]):::model
        Methods(["ObserveX() methods"]):::vm
        Wpf -->|"public properties and events"| Generator
        Generator -->|"writes"| Methods
    end
    Package(["Reactive package"]):::neutral
    App(["Your project"]):::vm
    Methods -->|"compiled into"| Package
    Package -->|"referenced by"| App
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

The generator reads only the referenced assemblies, not your source. The `RPFObservedAssemblies` MSBuild property lists the assemblies to read, separated by semicolons. The ribbon and theme projects set it. It writes one file for each namespace.

The classes are listed in the [`RPF.Reactive` reference](../reference/rpf-reactive.md#generated-extension-classes). See [observe properties](observe-properties.md) and [observe events](observe-events.md) for the code it writes.

### Every option

| Member of a WPF type | Generated |
| --- | --- |
| Public dependency property | An `ObserveX()` method |
| Public instance or static event of a class or interface | An `ObserveE()` method |
| Static event of a struct | An `ObserveE()` method |
| Attached event with public `AddEHandler` and `RemoveEHandler` | `Owner.ObserveE(element)` |
| Type that is not public | Nothing |
| Type in an `RPF` namespace | Nothing |
| Member marked obsolete as an error | Nothing |

### Performance

The generated methods call properties and events directly. They use no [reflection](../platform/native-aot-and-trimming.md), so they are safe for trimming and Native AOT.

This does not make your whole app ready for Native AOT. That also depends on your own code and your backend. A `Portable` app cannot yet be published trimmed or as Native AOT. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

### Differences from WPF

Microsoft's WPF has no observable packages. The `RPF.Reactive` packages build for both backends. On `Portable`, `ReactiveUI.RPF.Sdk` also adds `RPF.Reactive` with the other portable packages.

Types in `RPF.*` namespaces have no generated methods.

### Source

- `src/RPF.Reactive.Generators/ObservableMembersGenerator.cs`
- `src/RPF.Reactive.Generators/ObservableModelBuilder.cs`
- `src/RPF.Reactive/RPF.Reactive.Themes.targets`
- `src/RPF.Sdk/Sdk/Sdk.targets`

## See also

- [Observe properties](observe-properties.md)
- [Observe events](observe-events.md)
- [Ribbon](../controls/ribbon.md)
