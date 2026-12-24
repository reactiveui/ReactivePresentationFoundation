# Observables in five minutes

[Docs](../README.md) > [Reactive](README.md) > Observables in five minutes

**In one line:** An observable is a stream of values that you subscribe to, to run your code.

An observable is a stream of values that arrive over time. In C# its type is `IObservable<T>`, where `T` is the type of each value.

## Compare a value, a list and an observable

| You have | Type | How you get the values |
| --- | --- | --- |
| One value | `string` | Read it now. |
| Many values that already exist | `IEnumerable<string>` | You ask for the next one with `foreach`. |
| Many values that arrive later | `IObservable<string>` | It calls you when each one arrives. |

The text in a text box is a good example. It has a value now, and it gets new values while the user types.

## Subscribe to receive values

To subscribe is to give an observable the code to run for each value. A subscription is the `IDisposable` that `Subscribe` returns. To dispose is to end a subscription.

![A time line. After Subscribe, an observable sends the values 1, 2 and 3 to your code, one at a time. After Dispose, no more values arrive.](../images/reactive/observable-values-over-time.jpg)

This window shows how many characters you have typed.

```xml
<Window x:Class="Counter.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Counter" Width="300" Height="150">
    <StackPanel Margin="12">
        <TextBox x:Name="Message" />
        <TextBlock x:Name="Count" />
    </StackPanel>
</Window>
```

```csharp
using ReactiveUI.Primitives;
using System.Windows;
using System.Windows.Controls;

namespace Counter;

public partial class MainWindow : Window
{
    private readonly IDisposable _count;

    public MainWindow()
    {
        InitializeComponent();
        _count = Message.ObserveText()
            .Subscribe(text => Count.Text = $"{text.Length} characters");
    }

    protected override void OnClosed(EventArgs e)
    {
        _count.Dispose();
        base.OnClosed(e);
    }
}
```

The parts are:

1. `Message.ObserveText()` creates an observable of the `Text` property. Nothing happens yet.
2. `Subscribe` starts it. The observable sends the current text at once, then sends each new text.
3. `Dispose` stops it. Your code does not run again.

> [!WARNING]
> **Watch out: a subscription does not stop by itself.** Keep the `IDisposable` and dispose it when you finish.

`using ReactiveUI.Primitives;` lets you pass a lambda to `Subscribe`. ReactiveUI.Primitives is the library of observable tools that RPF installs for you.

## Change values on the way

An operator is a method that takes an observable and returns a new one. `Map` changes each value. `Keep` lets only some values through.

```csharp
Message.ObserveText()
    .Map(static text => text.Length)
    .Keep(static length => length > 10)
    .Subscribe(length => Count.Text = $"Long message: {length}");
```

`Map` turns the text into a number. `Keep` drops numbers of 10 or less. Each operator returns an observable, so you can chain them.

## Handle errors and completion

An observable can also report two other things:

- An error: something failed, and no more values will come.
- Completion: it finished normally, and no more values will come.

> [!NOTE]
> **RPF observables do not end themselves.** Property and event observables never complete or fail. They keep going until you dispose the subscription.

Observables that run a task can report both, so pass a second lambda to handle errors. See [Scheduling](scheduling.md).

## Go deeper

### How it works

`IObservable<T>` and `IObserver<T>` are standard .NET interfaces. The lambda forms of `Subscribe` come from ReactiveUI.Primitives. They wrap your lambdas in an observer.

The observables that RPF adds are cold. Nothing attaches until you subscribe, and each subscriber attaches on its own. See the [generated extension classes](../reference/rpf-reactive.md#generated-extension-classes).

| Stream | Value on subscribe | Ends by itself |
| --- | --- | --- |
| Property | The current value | No |
| Event | None | No |
| Task, through `Signal.FromAsync` | None until the task ends | Yes |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| Your lambda throws on a property or event value | The exception reaches the code that caused the value. |
| The same subscription gets the next value | It still runs. A throw does not dispose it. |
| A stream sends an error and you gave no error lambda | The error is thrown. |

### Threading

A stream does not change threads on its own. Values arrive on the thread that produces them. Use [`ObserveOn`](scheduling.md) to move them.

## See also

- [Observe properties](observe-properties.md)
- [Observe events](observe-events.md)
- [Subscriptions and lifetime](subscriptions-and-lifetime.md)
