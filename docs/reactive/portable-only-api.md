# Portable-only API

[Docs](../README.md) > [Reactive](README.md) > Portable-only API

**In one line:** The `Portable` backend adds a few members that Microsoft's WPF does not have.


> [!IMPORTANT]
> **Limit: these members are not on `WindowsWpf`.** They do not exist when your app uses that backend.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    where{"Is the member on both backends?"}:::neutral
    shared(["Call it directly, such as ObserveClick"]):::neutral
    guard(["Portable only: put the call inside #if RPF_PORTABLE"]):::view
    fallback{"Does WindowsWpf need the same behavior?"}:::neutral
    other(["Write it with WPF members under #else"]):::neutral
    none(["Close with #endif, with no #else"]):::neutral
    where -->|"yes"| shared
    where -->|"no"| guard
    guard --> fallback
    fallback -->|"yes"| other
    fallback -->|"no"| none
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

Most apps do not need them. Use the shared [property](observe-properties.md) and [event](observe-events.md) observables first.

## Guard the code

Portable builds define the `RPF_PORTABLE` [compilation symbol](../getting-started/project-options.md). Put portable-only calls inside `#if RPF_PORTABLE`, so both backends still compile.

```csharp
#if RPF_PORTABLE
// Gauge is your own control with an "Overload" routed event.
gauge.ObserveEvent(Gauge.OverloadEvent)
    .Subscribe(_ => Status.Text = "Overload")
    .DisposeWith(_subscriptions);
#else
gauge.AddHandler(Gauge.OverloadEvent, new RoutedEventHandler((_, _) => Status.Text = "Overload"));
#endif
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](subscriptions-and-lifetime.md) shows.

## Watch old and new property values

`ObserveChanges` returns an [observable](observables-in-five-minutes.md). It sends the old and new value of a [dependency property](../fundamentals/dependency-properties.md). Nothing is sent when you subscribe.

```csharp
#if RPF_PORTABLE
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows.Controls;

nameBox.ObserveChanges(TextBox.TextProperty)
    .Subscribe(change => Status.Text = $"{change.OldValue} became {change.NewValue}")
    .DisposeWith(_subscriptions);
#endif
```

The old and new values are `object?`.

## Watch any routed event

`ObserveEvent` takes the identifier of a [routed event](../fundamentals/routed-events.md), so it also works for events that you declare.

```csharp
#if RPF_PORTABLE
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;

panel.ObserveEvent(UIElement.LostMouseCaptureEvent)
    .Subscribe(e => Status.Text = e.RoutedEvent.Name)
    .DisposeWith(_subscriptions);
#endif
```

The values are `RoutedEventArgs`. Cast them if the event sends a more specific type.

## Keep a dispatcher running

A dispatcher lifetime scope stops a [dispatcher](../fundamentals/threading.md) from shutting down while you finish a task.

```csharp
#if RPF_PORTABLE
using (RPF.Threading.DispatcherLifetime.PreventShutdown(Dispatcher))
{
    AskTheUserToSave();
}
#endif
```

While the scope is open, `InvokeShutdown` throws `InvalidOperationException`. Queued work keeps running.

> [!WARNING]
> **Watch out: no `await` inside the scope.** The code after an `await` can run on another thread.

Follow these rules too:

- Open and dispose the scope on the dispatcher's own thread.
- You cannot open a scope after shutdown has started.

## Use the portable sequencer methods

The `RPF.Threading` namespace adds these ways to get a [sequencer](scheduling.md):

| Member | What it returns |
| --- | --- |
| `dispatcher.ToSequencer()` | A sequencer at `Normal` priority. |
| `dispatcher.ToSequencer(priority)` | A sequencer at your priority. |
| `dispatcher.GetSequencer(priority)` | A sequencer at your priority. |
| `new DispatcherSequencer(dispatcher, priority)` | The sequencer class itself. |

[`ToRpfSequencer`](scheduling.md) does the same job on both backends. Prefer it in shared code.

## Build a template with a method

The `Factory` property of `DataTemplate` and `ControlTemplate` takes a method that builds the elements. Microsoft's WPF does not have it.

```csharp
#if RPF_PORTABLE
TaskList.ItemTemplate = new DataTemplate
{
    Factory = static item => new TextBlock { Text = item.ToString() },
};
#endif
```

The method must return a new element each time. For a `DataTemplate`, the method receives the item, and RPF sets the element's `DataContext` to it. For a `ControlTemplate`, the method receives the control. Set `Factory` before the template is first used.

## Record drawing commands

`RPF.Presentation.DrawingRecorder` is a [`DrawingContext`](../graphics/drawings-and-visuals.md) that keeps a list of what you draw. Read the list from its `Commands` property. See [Graphics](../graphics/README.md).

## Find other additions

| Addition | Page |
| --- | --- |
| Compiled bindings (`RPF.CompiledBindings`) | [Compiled bindings](../data/compiled-bindings.md) |
| Registration types for trimming and Native AOT (`RPF.RuntimeTypeRegistry`) | [Platform](../platform/README.md) |
| Web browser extensions, such as `ObserveBrowserClosure` | [Platform](../platform/README.md) |

`button.ObserveClick()` is not on this list. It works on both backends.

## Go deeper

### How it works

| Member | What it does on `Subscribe` |
| --- | --- |
| `ObserveChanges` | Adds a subscriber to the object's [`ReactivePropertyStore`](reactive-property-store.md). |
| `ObserveEvent` | Adds one `EventHandler<RoutedEventArgs>` with `AddHandler`. |
| `ButtonBase.ObserveClick` | Calls `ObserveEvent(ClickEvent)`. |

`ObserveEvent` does not ask for handled events, so it does not receive them. It holds a lock while your code runs. A `Dispose` from another thread waits for that callback. It then queues the handler removal on the element's dispatcher.

`PreventShutdown` scopes can nest. Each scope is released on its own, and a second `Dispose` does nothing.

### Every option

`ObserveChanges` returns `IObservable<ReactivePropertyChange<object?>>`. Its [`Property`, `OldValue` and `NewValue`](../reference/rpf-core-and-platform.md) describe one change. `Property` is the store's key, not the `DependencyProperty`.

The dispatcher types are listed in [the WindowsBase reference](../reference/windows-base.md).

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| A `null` property or routed event | `ArgumentNullException` |
| `ObserveChanges` or `ObserveEvent` on another thread | `InvalidOperationException` |
| `ObserveChanges` on a frozen object | `InvalidOperationException` |
| Disposing a lifetime scope on another thread | `InvalidOperationException`. You can retry on the owner thread. |

### Extend or replace it

In WPF you cannot override `GetValue` or `SetValue`. The portable backend adds protected virtual methods behind them.

| Public method | Method you can override |
| --- | --- |
| `GetValue` | `GetValueCore` |
| `SetValue` | `SetValueCore` |
| `ClearValue` | `ClearValueCore` |
| `SetCurrentValue` | `SetCurrentValueCore` |

```csharp
#if RPF_PORTABLE
protected override void SetValueCore(DependencyProperty dp, object value)
{
    Log(dp.Name);
    base.SetValueCore(dp, value);
}
#endif
```

> [!WARNING]
> **Watch out: always call the base method.** If you do not, the value is not stored.

These methods run very often, so keep them small. To react to changes, prefer a property changed callback or an observable.

### Source

- `src/RPF.WindowsBase/DependencyObject.FrameworkNotifications.cs`
- `src/RPF.PresentationCore/UIElement.cs`
- `src/RPF.PresentationFramework/ButtonBase.cs`
- `src/RPF.WindowsBase/DispatcherLifetime.cs`

## See also

- [Observe events](observe-events.md)
- [Scheduling](scheduling.md)
- [Architecture and packages](../platform/README.md)
