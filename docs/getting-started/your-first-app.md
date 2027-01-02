# Build your first app

[Docs](../README.md) > [Getting started](README.md) > Build your first app

**In one line:** write a small greeting app to learn how an RPF project fits together.

You will make a small greeting app. It has a text box, a button and a line of text that changes.

Before you start, [install the SDK](installation.md). On Linux, also [set up Linux](linux-setup.md).

> [!NOTE]
> **On a Mac, install the macOS workload first.** Run `dotnet workload install macos`. See [macOS](../platform/macos.md).

## Create the project

Make an empty folder called `HelloRpf`. Add five files to it:

| File | What it holds |
| --- | --- |
| `HelloRpf.csproj` | The project settings. |
| `App.xaml` | The [`Application`](../core-concepts.md#what-a-window-is-made-of) for your app. |
| `App.xaml.cs` | The C# half of the application. |
| `MainWindow.xaml` | The layout of the window. |
| `MainWindow.xaml.cs` | The C# half of the window. |

### HelloRpf.csproj

```xml
<Project Sdk="RPF.Sdk/VERSION">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
```

Replace `VERSION` with your `RPF.Sdk` package version. `net11.0` means RPF draws the app itself, on Windows as well as Linux.

### App.xaml

```xml
<Application x:Class="HelloRpf.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="MainWindow.xaml" />
```

[`x:Class`](../core-concepts.md#how-xaml-and-c-work-together) names the C# class for this XAML. `StartupUri` names the window to open first.

### App.xaml.cs

```csharp
using System.Windows;

namespace HelloRpf;

public partial class App : Application;
```

You do not write a `Main` method. The build creates it from `App.xaml`.

### MainWindow.xaml

```xml
<Window x:Class="HelloRpf.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Hello RPF"
        Width="360"
        Height="220">
  <StackPanel Margin="20">
    <TextBlock Text="What is your name?" />
    <TextBox x:Name="NameBox" Margin="0,8,0,8" />
    <Button Content="Say hello" Click="OnSayHello" />
    <TextBlock x:Name="Greeting" Margin="0,12,0,0" FontSize="20" />
  </StackPanel>
</Window>
```

Each XML tag creates an object:

- `Window` creates the [window](../core-concepts.md#what-a-window-is-made-of) itself.
- A `StackPanel` places its children one under the other.
- A `TextBlock` shows text.
- A `TextBox` lets the user type.
- A `Button` runs code when the user clicks it.

Your C# uses each [`x:Name`](../core-concepts.md#how-xaml-and-c-work-together) to reach that object. `Margin` adds space around an object.

![The Hello RPF window. A StackPanel inside the Window holds, from top to bottom, a TextBlock with the question, a TextBox, a Button and a TextBlock with the greeting.](../images/getting-started/first-app-window-parts.jpg)

RPF turns this XAML into C# when you build.

> [!IMPORTANT]
> **Limit: not every tag works.** The build accepts a set list of tags and attributes. If you add one it does not know, the build tells you. See [XAML that the compiler rejects](troubleshooting.md#xaml-that-the-compiler-rejects).

### MainWindow.xaml.cs

This file is the window's [code-behind](../core-concepts.md#how-xaml-and-c-work-together). It keeps this first app short. In a larger app, put the logic in a [view model](../core-concepts.md#showing-your-data). See [observables and view models](../reactive/view-models.md).

```csharp
using System.Windows;

namespace HelloRpf;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void OnSayHello(object sender, RoutedEventArgs e) =>
        Greeting.Text = $"Hello, {NameBox.Text}!";
}
```

Call [`InitializeComponent`](../core-concepts.md#how-xaml-and-c-work-together) first, so that the named objects exist. `Click="OnSayHello"` connects the button to the `OnSayHello` method. `Click` is a [routed event](../core-concepts.md#properties-and-events).

## Run the app

Run this in the `HelloRpf` folder:

```sh
dotnet run
```

A window opens. Type your name and click **Say hello**.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Xaml(["Your .xaml files"]):::view --> XamlStep(["RPF XAML compiler"]):::model
    XamlStep --> Generated(["Generated C#"]):::neutral
    Code(["Your .cs files"]):::vm --> CSharpStep(["C# compiler"]):::model
    Generated --> CSharpStep
    CSharpStep --> App(["HelloRpf program"]):::neutral
    App --> Screen(["Window on screen"]):::view
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

> [!NOTE]
> **`RPF0004` is not an error.** The build prints it as a notice. It is a reminder that RPF is a preview. It is not an error.

## Update the greeting as the user types

RPF adds something that WPF does not have. You can watch a property or an event as an [observable](../core-concepts.md#what-rpf-adds-observables).

`Text` on a `TextBox` is a [dependency property](../core-concepts.md#properties-and-events). RPF creates an `ObserveText()` method for it. It gives you the current text first, then each new text.

Replace `MainWindow.xaml.cs` with this:

```csharp
using System.Windows;
using System.Windows.Controls;
using ReactiveUI.Primitives;

namespace HelloRpf;

public partial class MainWindow : Window
{
    private readonly IDisposable _nameSubscription;

    public MainWindow()
    {
        InitializeComponent();

        _nameSubscription = NameBox.ObserveText()
            .Subscribe(name => Greeting.Text = name.Length == 0 ? "Hello!" : $"Hello, {name}!");
    }

    protected override void OnClosed(EventArgs e)
    {
        _nameSubscription.Dispose();
        base.OnClosed(e);
    }

    private void OnSayHello(object sender, RoutedEventArgs e) =>
        Greeting.Text = $"Nice to meet you, {NameBox.Text}.";
}
```

Run the app again. The greeting now changes with each letter you type.

Two `using` lines matter here:

- `System.Windows.Controls` brings in `ObserveText()`. The method lives in the same namespace as `TextBox`.
- `ReactiveUI.Primitives` brings in the `Subscribe` method that takes a lambda.

> [!WARNING]
> **Watch out: subscriptions keep running.** Dispose each subscription when you finish with it. This code does that when the window closes.

## Go deeper

This part describes the `Portable` build of the app above.

### How it works

**The XAML build.** The `RPFCompileXaml` target runs before the C# compiler. It writes into `obj/rpf-xaml/<Configuration>/<TargetFramework>/`, such as `obj/rpf-xaml/Debug/net11.0/`.

| File | What it holds |
| --- | --- |
| `rpf-pages.inputs` | Each `Page` and `ApplicationDefinition` item, with its `Link` path. |
| `rpf-semantics.inputs` | Your C# files, references, symbols, `Nullable` and `LangVersion`. Compiled bindings read it. |
| `HelloRpf.App.g.cs`, `HelloRpf.MainWindow.g.cs` | One file for each `x:Class`. |
| `RpfResourceRegistry.g.cs` | Written when a page has a `ResourceDictionary` root. |
| `RpfXamlLiteralConverter.g.cs` | Written when a page sets a property of your own type from text. |

The compiler deletes the old `*.g.cs` files, then writes new ones. It reads eight or more pages in parallel.

**The generated class.** `HelloRpf.MainWindow.g.cs` adds these members to your class:

- One `internal` field for each `x:Name`.
- A public `InitializeComponent()` that runs once. A second call does nothing.
- For the application class only, a public `RunPortable()` method that returns `Task<int>`.

The application file also registers each `Window` page for `StartupUri`. It registers each page with `x:Class` for navigation and `Application.LoadComponent`.

**Startup.** The generated `Main` is in `RpfApplicationLauncher` and has `[STAThread]`.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TD
    Main(["Generated Main"]):::neutral --> Host(["WpfCompatibilityHost loads the app"]):::model
    Host --> Run(["App.RunPortable"]):::neutral
    Run --> Platform(["Install window, text and image services"]):::model
    Platform --> Splash(["Show the splash screen, if any"]):::view
    Splash --> Create(["Create App and call InitializeComponent"]):::vm
    Create --> Loop(["Application.Run opens StartupUri"]):::view
    Loop --> Stop(["Shut down and release providers"]):::neutral
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

[`WpfCompatibilityHost`](../reference/other-packages.md) loads your assembly into its own load context. That context makes names such as `PresentationFramework` resolve to the RPF files. A macOS app holds the RPF files only, so there the host uses the default load context. When the runtime cannot generate code, `Main` calls `RunPortable()` directly.

See [`Application`](../reference/system-windows-framework.md) for its members.

### Exceptions and edge cases

| Situation | Result |
| --- | --- |
| A page root has no `x:Class` and is not a `ResourceDictionary` | Build error `RPF1001`, "Root requires x:Class." |
| `x:Class` has no namespace | Build error `RPF1001`, "x:Class must contain a namespace." |
| Two pages use the same `x:Class` | Build error `RPF1001`, "Duplicate x:Class". |
| `RunPortable()` is called while the app runs | `InvalidOperationException`. |
| Providers take more than 10 seconds to shut down | `TimeoutException`. |

The first exception from startup or `Run` reaches `Main`, after cleanup runs.

### Differences from WPF

- The generated class is `public partial` and names no base class. Your code-behind must name it, such as `: Window`.
- An `internal partial class` in code-behind conflicts with the generated `public` part.
- The generated `.g.cs` files are in `obj/rpf-xaml/`, not beside the other files in `obj/`.
- `Main` is in `RpfApplicationLauncher`. Do not add a second `Main`.

### Source

- `src/RPF.Xaml.Compiler/Compiler.cs`
- `src/RPF.Sdk/Sdk/Sdk.targets`
- `src/RPF.Sdk/Sdk/WpfBootstrap.cs`
- `src/RPF.Wpf.Compatibility/WpfCompatibilityHost.cs`

## See also

- Read [core concepts](../core-concepts.md) to learn the terms this tutorial used.
- Learn how [XAML](../fundamentals/xaml.md) and [windows](../fundamentals/windows.md) work.
- Connect your screen to your data with [data binding](../data/README.md).
- Find more [reactive features](../reactive/README.md).
- [Publish your app](build-and-publish.md) for another computer.
