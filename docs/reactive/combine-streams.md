# Combine streams

[Docs](../README.md) > [Reactive](README.md) > Combine streams

**In one line:** Recipes that join, filter and delay observables for common jobs in a window.

These recipes use the [operators](observables-in-five-minutes.md) in ReactiveUI.Primitives, which RPF installs for you.

A signal is ReactiveUI.Primitives' name for an observable. So `Signal.FromAsync` and `Signal.Blend`, used below, each create an observable.

## Pick an operator

| Operator | What it does |
| --- | --- |
| `Map` | Changes each value. |
| `Keep` | Lets through only values that pass a test. |
| `Unique` | Drops a value that equals the one before it. |
| `Skip` | Drops the first values. |
| `Lead` | Sends a starting value before the others. |
| `SyncLatest` | Combines the newest value of two observables. |
| `Blend` | Merges several observables into one. |
| `Calm` | Waits for a quiet period, then sends the newest value. |
| `SwitchTo` | Follows only the newest inner observable. |
| `ObserveOn` | Moves values to another sequencer. |

`ObserveOn` and `Calm` can take a [sequencer](scheduling.md).

> [!NOTE]
> **Operator names can differ.** Other reactive libraries may use other names. For example, `Map` is what some call `Select`, and `Calm` is what some call `Throttle`.

Each recipe uses these lines:

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;
using RPF.Reactive;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
```

Each recipe also assumes a field that holds the subscriptions. See [Subscriptions and lifetime](subscriptions-and-lifetime.md).

```csharp
private readonly MultipleDisposable _subscriptions = new();
```

## Enable a button when two boxes have text

`SyncLatest` waits until both observables have a value. It then runs your function each time either one changes.

```xml
<StackPanel Margin="12">
    <TextBox x:Name="FirstName" />
    <TextBox x:Name="LastName" />
    <Button x:Name="Register" Content="Register" />
</StackPanel>
```

```csharp
FirstName.ObserveText()
    .SyncLatest(
        LastName.ObserveText(),
        static (first, last) => !string.IsNullOrWhiteSpace(first) && !string.IsNullOrWhiteSpace(last))
    .Unique()
    .Subscribe(ready => Register.IsEnabled = ready)
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](subscriptions-and-lifetime.md) shows.

Both text boxes send their current text when you subscribe. So the button starts in the right state.

![Four time lines. FirstName sends an empty value and then A. LastName sends an empty value and later L. SyncLatest sends false, false, then true. Unique drops the repeated false and sends false, then true.](../images/reactive/sync-latest-two-text-boxes.jpg)

## Show a slider value in a label

To only show the value, a [binding](../data/binding-sources.md) is simpler and needs no C#.

```xml
<TextBlock Text="{Binding Value, ElementName=Volume, StringFormat='Volume: {0:0}'}" />
```

Use the observable when the value is also the input to more steps.

```xml
<StackPanel Margin="12">
    <Slider x:Name="Volume" Maximum="100" Value="50" />
    <TextBlock x:Name="VolumeLabel" />
</StackPanel>
```

```csharp
Volume.ObserveValue()
    .Map(static value => $"Volume: {value:0}")
    .Unique()
    .Subscribe(text => VolumeLabel.Text = text)
    .DisposeWith(_subscriptions);
```

`Unique` compares the formatted text. The label only changes when the number you see changes.

## Search as you type

A search should wait until the user pauses. It should also ignore the answer to an older search.

```xml
<DockPanel Margin="12">
    <TextBox x:Name="Query" DockPanel.Dock="Top" />
    <ListBox x:Name="Results" />
</DockPanel>
```

```csharp
var ui = Dispatcher.ToRpfSequencer(DispatcherPriority.Normal);

Query.ObserveText()
    .Map(static text => text.Trim())
    .Calm(TimeSpan.FromMilliseconds(300), ui)
    .Unique()
    .Map(static text => Signal.FromAsync(token => SearchAsync(text, token)))
    .SwitchTo()
    .ObserveOn(ui)
    .Subscribe(found => Results.ItemsSource = found)
    .DisposeWith(_subscriptions);
```

```csharp
private static async Task<string[]> SearchAsync(string text, CancellationToken token)
{
    string[] fruit = ["apple", "banana", "cherry", "grape", "mango"];

    // Stands in for a call to a database or web service.
    await Task.Delay(200, token).ConfigureAwait(false);
    return Array.FindAll(fruit, item => item.Contains(text, StringComparison.OrdinalIgnoreCase));
}
```

![Two time lines. The user types m, ma and man quickly. Calm sends nothing until 300 milliseconds pass without a key, then sends only man.](../images/reactive/calm-waits-for-quiet.jpg)

The steps are:

1. `Calm` waits until no key has arrived for 300 milliseconds.
2. `Unique` skips a search for the same text as last time.
3. `Signal.FromAsync` turns your task into an observable.
4. `SwitchTo` drops the older search and cancels its token when a new one starts.
5. `ObserveOn(ui)` moves the answer back to the user interface thread.

> [!WARNING]
> **Watch out: one error ends the stream.** Later typing then does nothing. Catch expected errors inside `SearchAsync`, and return an empty array.

## Merge several buttons into one stream

`Blend` sends every value from every source as it arrives.

```csharp
Signal.Blend(
        BoldButton.ObserveClick().Map(static _ => "bold"),
        ItalicButton.ObserveClick().Map(static _ => "italic"))
    .Subscribe(command => Status.Text = $"You chose {command}")
    .DisposeWith(_subscriptions);
```

## Go deeper

### How it works

Each operator returns a new observable and does nothing yet. `Subscribe` walks back up the chain and subscribes to each source. Values then flow down on the thread that produced them.

| Operator | First output | Thread of the output |
| --- | --- | --- |
| `Map`, `Keep`, `Unique` | With the source's first value | The source's thread |
| `SyncLatest` | After both sources have sent a value | The thread of the newest value |
| `Calm` | After the quiet period | The sequencer you pass, or the thread pool |
| `SwitchTo` | With the newest inner value | The inner observable's thread |
| `ObserveOn` | When the sequencer runs it | The sequencer's thread |

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| The function in `SyncLatest` throws | The stream ends with that error. |
| The comparer in `Unique` throws | The stream ends with that error. |
| An error reaches `Subscribe` with no error lambda | The error is thrown again on that thread. |
| A source is `null` | `ArgumentNullException` |

`Unique` compares with the default equality for the type. Pass an `IEqualityComparer<T>` to change that.

### Performance

- Each subscription to a chain creates its own observers. Two subscribers run the chain twice.
- Put `Keep` and `Unique` early, so later steps run less often.
- `Signal.FromAsync` starts a new task for each subscription.

### Source

The operators are in the ReactiveUI.Primitives library, not in RPF. RPF references it as the `ReactiveUI.Primitives` package.

## See also

- [Scheduling](scheduling.md)
- [Observables and view models](view-models.md)
- [Text box](../controls/text-box.md)
- [Slider](../controls/slider.md)
