# RPF reactive members and ReactiveUI

[Docs](../README.md) > [Comparisons](README.md) > ReactiveUI

**In one line:** RPF watches your controls, ReactiveUI builds the classes behind them, and you can use both.

RPF's reactive members and ReactiveUI solve different problems. The reactive members turn properties and events of controls into [observables](../reactive/observables-in-five-minutes.md). ReactiveUI helps you build the classes behind your screens.

## Tell the two apart

**RPF's reactive members** are methods such as `ObserveText()` on WPF controls. They come in the `RPF.Reactive` packages. See [Reactive RPF](../reactive/README.md).

**ReactiveUI** is a cross-platform model-view-viewmodel (MVVM) framework. MVVM is a way to split an app into data (model), screen (view) and screen logic ([view model](../data/data-binding.md)).

Both build on [ReactiveUI.Primitives](https://github.com/reactiveui/Primitives), a library of observable tools. It has its own names for [operators](../reactive/observables-in-five-minutes.md), such as `Map`, `SyncLatest`, `Unique` and `Calm`. See [Combine streams](../reactive/combine-streams.md).

> [!IMPORTANT]
> **Limit: RPF has no ReactiveUI integration.** RPF references ReactiveUI.Primitives, not ReactiveUI. You add ReactiveUI packages yourself. The package name `ReactiveUI.RPF.Sdk` does not mean that ReactiveUI is included.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    View(["Window and controls"]):::view
    Members(["RPF reactive members"]):::view
    Model(["View model with ReactiveUI"]):::vm
    Primitives(["ReactiveUI.Primitives"]):::model
    View -->|"observed by"| Members
    Members -->|"send values to"| Model
    Members -->|"built on"| Primitives
    Model -->|"built on"| Primitives
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
```

## Choose which to use

Choose by what your code talks to.

| You want to | Use |
| --- | --- |
| React to a control in a window: typing, clicks, size | RPF reactive members |
| Keep screen logic in a class you can test without a window | ReactiveUI |
| Both: a window with a testable view model | Both together |

For a small app, the reactive members with [data binding](../data/data-binding.md) can be enough.

## Compare common tasks


| Task | RPF reactive members | ReactiveUI |
| --- | --- | --- |
| Observe a property | `textBox.ObserveText()` for dependency properties. `ObserveValue(property)` for your own. | `this.WhenAnyValue(x => x.UserName)` for view model and view properties. `WhenAny` also tells you which object and property changed. |
| First value | The current value, then each change. | The current value, then each change. |
| Observe an event | `button.ObserveClick()` for WPF events. | No per-control methods. Use `Signal.FromEvent` or the `ReactiveUI.Primitives.ObservableEvents` package. |
| Commands | No command type of its own. Use WPF [commands](../fundamentals/commands.md). | `ReactiveCommand` is an `ICommand`. It also reports results, errors, whether it is running and whether it can run. |
| View model properties | No framework. See [view models](../reactive/view-models.md). | `ReactiveObject`, `[Reactive]`, and `ToProperty` or `[ObservableAsProperty]` for values computed from an observable. |
| User interface thread | `Dispatcher.ToRpfSequencer()` | `RxSchedulers.MainThreadScheduler`, which `WithWpf()` sets for WPF. Commands report results on it by default. |
| Lifetime | You keep each `IDisposable` and dispose it, often in `Unloaded` or `OnClosed`. | `WhenActivated` disposes for you when a view or view model leaves the screen. |


### Check how observation works

The answers below depend on [source generators](../reactive/packages.md) and [reflection](../platform/native-aot-and-trimming.md). Reflection matters when you publish with trimming or Native AOT.

| Question | RPF reactive members | ReactiveUI |
| --- | --- | --- |
| Who writes the observing code? | A generator, when RPF itself is built. | A generator from ReactiveUI.Binding, when your project is built. |
| Reflection? | None in the generated members. | None for lambdas written directly in the call. Methods ending in `Unsafe` use reflection, for paths built while the app runs. |
| Safe for trimming and Native AOT? | The generated members are. | The generated bindings are. The `Unsafe` methods are not. |

Safe members do not make a whole app safe. A portable RPF app cannot be published trimmed or as Native AOT. See [Native AOT and trimming](../platform/native-aot-and-trimming.md).

> [!WARNING]
> **Watch out: paths the generator cannot read.** A plain `WhenAnyValue` call compiles even if you pass the lambda in a variable. It then throws when it runs. Write the lambda inside the call.

## Write the same task both ways

The task is to show a greeting that follows a text box. Both versions use this window.

```xml
<Window x:Class="Greeter.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Greeter" Width="300" Height="150">
    <StackPanel Margin="12">
        <TextBox x:Name="NameBox" />
        <Label x:Name="Greeting" />
    </StackPanel>
</Window>
```

### With RPF's reactive members

This works on both [backends](../getting-started/backends-and-platforms.md).

```csharp
using ReactiveUI.Primitives;
using System.Windows;
using System.Windows.Controls;

namespace Greeter;

public partial class MainWindow : Window
{
    private readonly IDisposable _greeting;

    public MainWindow()
    {
        InitializeComponent();
        _greeting = NameBox.ObserveText()
            .Subscribe(text => Greeting.Content = $"Hello, {text}");
    }

    protected override void OnClosed(EventArgs e)
    {
        _greeting.Dispose();
        base.OnClosed(e);
    }
}
```

### With ReactiveUI

Add the `ReactiveUI.WPF` package. This version is for the `WindowsWpf` backend.

```csharp
using ReactiveUI;
using ReactiveUI.Primitives;
using System.Windows;

namespace Greeter;

public partial class MainWindow : Window
{
    private readonly IDisposable _greeting;

    public MainWindow()
    {
        InitializeComponent();
        _greeting = this.WhenAnyValue(static view => view.NameBox.Text)
            .Subscribe(text => Greeting.Content = $"Hello, {text}");
    }

    protected override void OnClosed(EventArgs e)
    {
        _greeting.Dispose();
        base.OnClosed(e);
    }
}
```

A full ReactiveUI app usually derives the window from `ReactiveWindow<TViewModel>` and subscribes inside `WhenActivated`. See the [ReactiveUI documentation](https://www.reactiveui.net/documentation/reactiveui/).

> [!IMPORTANT]
> **Limit: `ReactiveUI.WPF` is for Windows only.** It is built for `-windows` and .NET Framework targets, so a portable project cannot use it. RPF has not tested `WhenAnyValue` on controls in the `Portable` backend. Use `ObserveText()` there.

## Use both together

Let the reactive members watch the controls. Let ReactiveUI hold the logic. The core `ReactiveUI` package does not depend on a user interface framework, so a view model can use it on each system.

```csharp
using ReactiveUI;
using ReactiveUI.SourceGenerators;

namespace Greeter;

public partial class GreeterViewModel : ReactiveObject
{
    [Reactive]
    public partial string Name { get; set; } = string.Empty;

    public IObservable<string> Greeting =>
        this.WhenAnyValue(static model => model.Name, static (string name) => $"Hello, {name}");
}
```

Connect the view model in the window. The first subscription sends the text to the view model. The second shows the result.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;
using System.Windows.Controls;

namespace Greeter;

public partial class MainWindow : Window
{
    private readonly GreeterViewModel _model = new();
    private readonly MultipleDisposable _subscriptions = new();

    public MainWindow()
    {
        InitializeComponent();

        _subscriptions.Add(NameBox.ObserveText()
            .Subscribe(text => _model.Name = text));

        _subscriptions.Add(_model.Greeting
            .Subscribe(greeting => Greeting.Content = greeting));
    }

    protected override void OnClosed(EventArgs e)
    {
        _subscriptions.Dispose();
        base.OnClosed(e);
    }
}
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** This example uses `Add`, which works on both backends. See [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md).

Start ReactiveUI once, before you use it. ReactiveUI and `ToRpfSequencer` use the same `ISequencer` interface. So you can pass the [sequencer](../reactive/scheduling.md) in your `Application` class:

```csharp
using ReactiveUI.Builder;
using RPF.Reactive;
using System.Windows;

namespace Greeter;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        RxAppBuilder.CreateReactiveUIBuilder()
            .WithMainThreadScheduler(Dispatcher.ToRpfSequencer())
            .WithCoreServices()
            .BuildApp();
    }
}
```

On `WindowsWpf` with `ReactiveUI.WPF`, call `.WithWpf()` instead of those two `With` lines.

> [!NOTE]
> **Use the `ReactiveUI` packages.** Do not use the `ReactiveUI.Reactive` packages with `ToRpfSequencer`. The `.Reactive` packages use System.Reactive's scheduler type, which is a different type.

RPF does not test ReactiveUI with the `Portable` backend. Check your own app there.

## See also

- [Observables and view models](../reactive/view-models.md)
- [Scheduling](../reactive/scheduling.md)
- [Subscriptions and lifetime](../reactive/subscriptions-and-lifetime.md)
- [ReactiveUI repository](https://github.com/reactiveui/ReactiveUI)
