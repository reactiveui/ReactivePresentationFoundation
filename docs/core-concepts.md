# Core concepts

[Docs](README.md) > Core concepts

**In one line:** the ideas that every RPF and WPF application uses, each explained once.

Read this page before any other. The other pages use these terms without explaining them again. Each term links to the page that teaches it in full.

> [!NOTE]
> **These terms mean the same thing in WPF.** RPF keeps the API of Windows Presentation Foundation (WPF), so every idea on this page is a WPF idea too. The last two sections cover what RPF adds.

## How the pieces fit

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    xaml(["XAML file: what the window shows"]):::view
    code(["Code-behind: what happens on a click"]):::view
    window(["Window: a tree of elements"]):::view
    vm(["View model: your data and actions"]):::vm
    backend(["Backend: draws the window"]):::model
    xaml -->|"built into"| window
    code -->|"built into"| window
    vm -->|"data binding"| window
    window -->|"drawn by"| backend
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## The frameworks and tools

| Term | What it means |
| --- | --- |
| WPF | Windows Presentation Foundation. Microsoft's framework for desktop applications on Windows. |
| RPF | Reactive Presentation Foundation. It gives you the WPF API on Windows, Linux and macOS, and adds reactive members. |
| .NET SDK | The tools that build your project. You run them with the `dotnet` command. |
| .NET runtime | The program that runs your built application. |
| NuGet package | A library you download and add to a project. RPF comes as NuGet packages. |
| `ReactiveUI.RPF.Sdk` | The package that tells `dotnet` how to build an RPF project. You name it in the first line of your project file. See [installation](getting-started/installation.md). |
| Target framework | The .NET version your project builds for, such as `net11.0`. See [target frameworks](getting-started/target-frameworks.md). |

## What a window is made of

| Term | What it means | Learn more |
| --- | --- | --- |
| XAML | A markup language, based on XML, that describes a user interface as a tree of elements. | [XAML](fundamentals/xaml.md) |
| Element | One object in your user interface, such as a button or a panel. You create it with a XAML tag or in C#. | [XAML](fundamentals/xaml.md) |
| Control | An element the user can see and use, such as a button or a text box. | [Controls](controls/README.md) |
| Panel | An element that arranges its child elements, such as a `Grid` or a `StackPanel`. | [Layout](fundamentals/layout.md) |
| Window | One top-level frame on the screen, with a title bar and your content inside it. | [Windows](fundamentals/windows.md) |
| `Application` | The object that stands for your whole running app. It opens the first window. | [Application](fundamentals/application.md) |
| Layout | The process that gives every element a size and a position. | [Layout](fundamentals/layout.md) |
| Device-independent unit | The unit of every size and position. One unit is 1/96 of an inch, so your layout looks the same size on every screen. | [Layout](fundamentals/layout.md) |
| Tree of elements | Every element sits inside a parent element, up to the window. The logical tree is the tree as you wrote it. The visual tree also includes the elements inside each control's template. | [Trees](fundamentals/trees.md) |

## How XAML and C# work together

A window has two files. `MainWindow.xaml` describes what the window shows. `MainWindow.xaml.cs` holds the C# that reacts to the user.

```xml
<Window x:Class="MyApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Hello">
    <Button x:Name="SaveButton" Content="Save" Click="OnSave" />
</Window>
```

```csharp
using System.Windows;

namespace MyApp;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private void OnSave(object sender, RoutedEventArgs e) => SaveButton.Content = "Saved";
}
```

| Term | What it means |
| --- | --- |
| Code-behind | The C# file that belongs to a XAML file. It holds the event handlers for that window or control. |
| `x:Class` | Names the C# class that the XAML file and the code-behind build together. The class is `partial` because it is written in two files. |
| `InitializeComponent()` | The method that creates the objects described in the XAML. Call it first in the constructor. |
| `x:Name` | Gives an element a name that your C# can use, such as `SaveButton`. |
| `xmlns` and prefixes | An `xmlns` line maps a prefix to a set of types. `x:` is the XAML language itself. A line such as `xmlns:local="clr-namespace:MyApp"` lets you write `<local:MyControl />` for your own classes. |
| Attribute | Sets a property (`Content="Save"`) or names an event handler (`Click="OnSave"`). |
| Markup extension | A value in braces, such as `{Binding Name}` or `{StaticResource Accent}`. It is worked out when the XAML loads. |
| Event handler | A method that runs when an event happens, such as `OnSave` for `Click`. |

See [XAML](fundamentals/xaml.md) for the whole language.

## Properties and events

| Term | What it means | Learn more |
| --- | --- | --- |
| Dependency property | A property that the UI system stores and tracks for you. Because the system tracks it, a binding, a style or an animation can set it, and you can be told when it changes. Most properties of elements are dependency properties. | [Dependency properties](fundamentals/dependency-properties.md) |
| Attached property | A dependency property that one class defines and you set on another element. `Grid.Row="1"` on a `Button` tells the `Grid` where to put that button. | [Attached properties](fundamentals/attached-properties.md) |
| Routed event | An event that travels through the tree of elements, so a parent can handle an event from its child. A `Preview` event travels down from the window first. The matching event then travels up from the source. | [Routed events](fundamentals/routed-events.md) |
| Command | An object that stands for an action, such as Save. A button or a key runs it, and it says whether it can run now. | [Commands](fundamentals/commands.md) |
| Focus | The one element that receives key presses. | [Focus and keyboard navigation](fundamentals/focus-and-keyboard-navigation.md) |

## Look and feel

| Term | What it means | Learn more |
| --- | --- | --- |
| Resource | An object, such as a brush or a style, stored under a key so that many elements can share it. | [Resources](fundamentals/resources.md) |
| Style | A set of property values that you apply to many elements at once. | [Styles and triggers](fundamentals/styles-and-triggers.md) |
| Trigger | A rule in a style or a template. It changes property values while a condition is true, or starts an action when an event happens. | [Styles and triggers](fundamentals/styles-and-triggers.md) |
| Control template | The tree of elements that draws a control. Replacing it changes how the control looks, not what it does. | [Templates](fundamentals/templates.md) |
| Theme | The built-in look of all the controls: their colors, borders and shapes. | [Themes](fundamentals/themes.md) |
| Brush | An object that says how to paint an area, such as with one color or a gradient. | [Brushes](graphics/brushes.md) |

> [!WARNING]
> **Watch out: "resource" has a second meaning.** A resource file is a file, such as an image, built into your application. A resource in XAML is an object stored under a key. The pages say "resource file" when they mean the first.

## Showing your data

| Term | What it means | Learn more |
| --- | --- | --- |
| View model | A class that holds the data and actions for one screen. It knows nothing about the controls that show it. | [Data binding](data/data-binding.md) |
| Data binding | A link between a property of an element and a property of your data. When one changes, the other updates. People also say "a binding". | [Data binding](data/data-binding.md) |
| Source and target | The source is the object a binding reads from. The target is the element property that the binding sets. | [Data binding](data/data-binding.md) |
| Data context | The object that an element's bindings read from when you name no other source. An element inherits it from its parent. | [Data binding](data/data-binding.md) |
| Change notification | A binding learns about a later change only if your class tells it. A view model does this with `INotifyPropertyChanged`. A list does it with `ObservableCollection<T>`. | [Data binding](data/data-binding.md) |
| Data template | A description of how to show one data object. A list uses it to draw each item. | [Data templates](data/data-templates.md) |

## Threads

The UI thread is the one thread that owns your windows and elements. Only this thread can change them.

The dispatcher is the object that runs work on the UI thread, one item at a time. Code on another thread asks the dispatcher to run its update. See [threading](fundamentals/threading.md).

> [!WARNING]
> **Watch out: do not touch an element from a background thread.** It throws `InvalidOperationException`. After an `await` in an event handler you are back on the UI thread, so that code is safe.

## What RPF adds: observables

An observable is a stream of values that arrive over time. In C# its type is `IObservable<T>`.

RPF gives every dependency property and every event a method that returns an observable. The method is named `Observe` plus the member name, such as `ObserveText()` or `ObserveClick()`.

```csharp
using System.Windows.Controls;
using ReactiveUI.Primitives;

IDisposable subscription = NameBox.ObserveText()
    .Subscribe(text => Greeting.Text = $"Hello, {text}");
```

| Term | What it means |
| --- | --- |
| Subscribe | To give an observable the code to run for each value. A property observable sends the current value first, then each change. |
| Subscription | The `IDisposable` that `Subscribe` returns. |
| Dispose | To end a subscription. Call `Dispose()` when the window or control that owns it closes. |
| Operator | A method that takes an observable and returns a new one, such as one that waits for the user to stop typing. |

> [!WARNING]
> **Watch out: dispose every subscription.** A subscription that you never dispose keeps its handler, and the objects the handler uses, alive.

Start with [observables in five minutes](reactive/observables-in-five-minutes.md). The pages after this one show a short "Observe it" example for a feature and do not explain these terms again.

## What RPF adds: backends

A backend is the engine that runs and draws your app. RPF has two. You choose one with the `RPFBackend` property in your project file.

| Backend | What runs your app | Where it runs |
| --- | --- | --- |
| `WindowsWpf` | Microsoft's WPF | Windows only |
| `Portable` | RPF's own runtime, drawn with the Skia graphics library | Windows, Linux and macOS |

The portable XAML compiler is the tool that turns your XAML into C# when you build for the `Portable` backend.

> [!IMPORTANT]
> **Limit: the portable XAML compiler accepts a fixed list of elements and attributes.** When a page says the compiler does not accept something, create that element or set that property in C# instead. The build reports `RPF1001` for an element it does not accept.

> [!IMPORTANT]
> **Limit: a `Portable` app cannot yet be published trimmed, as Native AOT, as ReadyToRun or as a single file.** The build stops with `RPF0011`. See [Native AOT and trimming](platform/native-aot-and-trimming.md).

Code that must differ between the backends can test the `RPF_PORTABLE` symbol with `#if`. See [backends and platforms](getting-started/backends-and-platforms.md) to choose a backend.

## Next

- [Install RPF](getting-started/installation.md) and [build your first app](getting-started/your-first-app.md).
- Look up any other term in the [glossary](glossary.md).
