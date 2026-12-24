# Observables and view models

[Docs](../README.md) > [Reactive](README.md) > Observables and view models

**In one line:** Keep screen logic in a view model, and connect it to your window with observables.

A view model is a class that holds the data and actions for one screen. It knows nothing about the controls that show it. That keeps your window code small and easy to test.

> [!IMPORTANT]
> **Limit: no view model framework.** RPF does not include one.

The usual WPF practice is a view model with [data binding](../data/data-binding.md) and [commands](../fundamentals/commands.md). Start there, and add observables where you need to filter, delay or combine values.

## Make a view model

A `BehaviorSignal<T>` is a [signal](combine-streams.md) that you can also push values into. It remembers the newest value and sends it to each new subscriber.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace MyApp;

public sealed class SignUpViewModel : IDisposable
{
    private readonly BehaviorSignal<string> _userName = new(string.Empty);

    public IObservable<bool> CanSignUp => _userName
        .Map(static name => name.Trim().Length >= 3)
        .Unique();

    public void SetUserName(string name) => _userName.OnNext(name);

    public void Dispose() => _userName.Dispose();
}
```

The view model does not know about text boxes or buttons.

## Connect the view

The view is the window or control that the user sees. Connect it in two directions:

- Send what the user does to the view model.
- Show what the view model reports.

`SignUpWindow.xaml`:

```xml
<Window x:Class="MyApp.SignUpWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Sign up" Width="300" Height="160">
    <StackPanel Margin="16">
        <TextBox x:Name="UserName" />
        <Button x:Name="SignUp" Content="Sign up" />
    </StackPanel>
</Window>
```

`SignUpWindow.xaml.cs`:

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;
using System.Windows.Controls;

namespace MyApp;

public partial class SignUpWindow : Window
{
    private readonly SignUpViewModel _model = new();
    private readonly MultipleDisposable _subscriptions = new();

    public SignUpWindow()
    {
        InitializeComponent();

        UserName.ObserveText()
            .Subscribe(_model.SetUserName)
            .DisposeWith(_subscriptions);

        _model.CanSignUp
            .Subscribe(ready => SignUp.IsEnabled = ready)
            .DisposeWith(_subscriptions);
    }

    protected override void OnClosed(EventArgs e)
    {
        _subscriptions.Dispose();
        _model.Dispose();
        base.OnClosed(e);
    }
}
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](subscriptions-and-lifetime.md) shows.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    box(["1. The user types in UserName"]):::view
    set(["2. The window calls SetUserName"]):::view
    model(["3. The view model checks the name"]):::vm
    ready(["4. CanSignUp reports true or false"]):::vm
    button(["5. The window enables or disables SignUp"]):::view
    box --> set
    set --> model
    model --> ready
    ready --> button
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Use data binding too

You do not have to use observables for everything. A view model that implements `INotifyPropertyChanged` works with XAML data binding, as it does in WPF. See [data binding](../data/data-binding.md).

| Need | Good choice |
| --- | --- |
| Show a value from the view model | Data binding |
| React to typing, with a delay or a filter | An observable |
| Run an application action when a button is pressed | A command |
| Change something on the screen when a button is pressed | `ObserveClick()` or a `+=` handler |


## Use another reactive library

The observables use the standard .NET `IObservable<T>` interface. Code that accepts that interface can use them. RPF does not add features for a particular view model library.

## Go deeper

### How it works

`BehaviorSignal<T>` comes from ReactiveUI.Primitives. It keeps the newest value and a list of observers. `Subscribe` sends the stored value at once, and `OnNext` sends to all observers.

In the example, `CanSignUp` builds a new chain each time you read it. Each chain has its own `Unique` memory.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `OnNext` with the value it already holds | Sent again. Add `Unique` to drop it. |
| `Subscribe` after `Dispose` | `ObjectDisposedException` |
| Reading `Value` after `Dispose` | `ObjectDisposedException` |
| `OnNext` after `Dispose` | No observer receives it. |
| `Subscribe` after `OnError` | The new observer gets the error at once. |

### Threading

The signal is safe to call from several threads. It does not move values to the UI thread. If a background thread calls `OnNext`, add [`ObserveOn`](scheduling.md) before you change a control.

### Performance

Each read of a property like `CanSignUp` allocates a new chain. Store it in a field when several callers need it. Each subscriber still runs the operators separately.

## See also

- [Combine streams](combine-streams.md)
- [Subscriptions and lifetime](subscriptions-and-lifetime.md)
- [Reactive property store](reactive-property-store.md)
