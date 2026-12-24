# Observe events

[Docs](../README.md) > [Reactive](README.md) > Observe events

**In one line:** Call `ObserveE()` to receive a WPF event as an observable of its arguments.

RPF gives each public WPF event an `ObserveE()` method, where `E` is the event name. It returns an [observable](observables-in-five-minutes.md). The values are the event arguments.

A `+=` handler is simpler for one event that needs a few lines of code. Use an observable when you filter, delay or combine events, or dispose several together. For application actions such as Save, bind a [command](../fundamentals/commands.md) instead.

## Observe one event

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;
using System.Windows.Controls.Primitives;

IObservable<RoutedEventArgs> checks = toggle.ObserveChecked();

checks.Subscribe(_ => status.Text = "On")
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](subscriptions-and-lifetime.md) shows.

`DisposeWith` keeps the subscription in a group so you can stop it later. See [Subscriptions and lifetime](subscriptions-and-lifetime.md).

An event observable sends a value only when the event happens. It does not send anything when you subscribe.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    create(["1. ObserveChecked creates the observable: no handler yet"]):::neutral
    subscribe(["2. Subscribe adds the event handler"]):::model
    raise(["3. Each Checked event runs your code"]):::view
    dispose(["4. Dispose removes the handler"]):::neutral
    create --> subscribe
    subscribe --> raise
    raise --> dispose
    classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
    classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
    classDef model fill:#F3E5F5,stroke:#7A3DFF,color:#2E1437
    classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

## Observe routed events

`Checked` and `Loaded` are [routed events](../fundamentals/routed-events.md).

```csharp
using System.Windows;
using System.Windows.Controls.Primitives;

IObservable<RoutedEventArgs> clicks = button.ObserveClick();
IObservable<RoutedEventArgs> loaded = panel.ObserveLoaded();
IObservable<RoutedEventArgs> unchecks = toggle.ObserveUnchecked();
```

A handled event is one where an earlier handler set `Handled` to `true`.

> [!WARNING]
> **Watch out: handled events do not arrive.** An observable does not receive them, the same as a `+=` handler.

## Observe ordinary events

Events that are not routed work the same way.

```csharp
using System.ComponentModel;
using System.Windows;

IObservable<DependencyPropertyChangedEventArgs> contexts = panel.ObserveDataContextChanged();
IObservable<CancelEventArgs> closing = window.ObserveClosing();
IObservable<EventArgs> closed = window.ObserveClosed();
```

`Closing` sends its arguments while the window is still closing. Your lambda can set `Cancel` to `true`.

```csharp
this.ObserveClosing()
    .Subscribe(e => e.Cancel = hasUnsavedChanges)
    .DisposeWith(_subscriptions);
```

## Observe attached events

An attached event is a routed event that one type defines and many other objects can receive. `Mouse.MouseDown` is an example. Call the method on the type that defines the event, and pass the object.

```csharp
using System.Windows.Input;

IObservable<MouseButtonEventArgs> presses = Mouse.ObserveMouseDown(panel);
IObservable<KeyEventArgs> keys = Keyboard.ObserveKeyDown(panel);
```

## Observe static events

A static event belongs to a type, not to an object. Call the method on the type.

```csharp
using System.Windows.Interop;

IObservable<EventArgs> idle = ComponentDispatcher.ObserveThreadIdle();
```

> [!WARNING]
> **Watch out: static events leak.** A static event keeps your subscription alive for as long as the app runs. Always dispose it.

## Observe events of an interface

Events that an interface declares are available on the interface.

```csharp
using System.ComponentModel;

public static IObservable<EventArgs> CurrentChanges(ICollectionView view) =>
    view.ObserveCurrentChanged();
```

`ICollectionView` is the interface of a [collection view](../data/collection-views.md).

## Read the naming rules

| Event | Method | Value type |
| --- | --- | --- |
| Event `E` on an object | `element.ObserveE()` | The event arguments |
| Attached event `Owner.E` | `Owner.ObserveE(element)` | The event arguments |
| Static event `Owner.E` | `Owner.ObserveE()` | The event arguments |
| Event whose plain name a property already uses | `ObserveEEvent()` | The event arguments |
| Handler with no parameters | `ObserveE()` | `RxVoid` |

`RxVoid` is a type that carries no information. It means "this happened". It is in the `ReactiveUI.Primitives` namespace.

WPF members marked obsolete have obsolete observable methods, so the compiler warns you in the same way.

## Watch events with unusual handlers

Some event handlers take arguments by reference, return a value or have more than two parameters. These give an observable of a tuple. The tuple fields are named after the parameters.

```csharp
using System.Windows.Interop;

IObservable<(MSG Msg, bool Handled)> messages = ComponentDispatcher.ObserveThreadFilterMessage();
```

The tuple holds the values as the handler received them.

> [!IMPORTANT]
> **Limit: you cannot answer these events.** The observable leaves reference arguments unchanged and returns the default value. To mark a message as handled, add an ordinary `+=` handler.

`host.ObserveMessageHook()` follows the same rule, where `host` is an `HwndHost`. `HwndHost` [hosts a native Windows window](../platform/interop.md), so it only works on Windows.

## Watch events on your own types

The generated methods cover WPF's types. They do not cover events that you declare.

To watch a dependency property on your own control, use [`ObserveValue`](observe-properties.md). For your own routed events on the portable backend, see [`ObserveEvent`](portable-only-api.md).

## Go deeper

### How it works

The generator writes one call for each event. This is a simplified copy for `ToggleButton.Checked`:

```csharp
public IObservable<RoutedEventArgs> ObserveChecked() =>
    ObservableEvents.Create<ToggleButton, RoutedEventHandler, RoutedEventArgs>(
        source,
        static o => (_, e) => o.OnNext(e),
        static (s, h) => s.Checked += h,
        static (s, h) => s.Checked -= h);
```

| Step | What happens |
| --- | --- |
| `ObserveChecked()` | Creates the observable. No handler is added. |
| `Subscribe` | Creates one handler and adds it with `+=`. |
| The event is raised | Your code runs on the raising thread, inside the event. |
| `Dispose` | Delivery stops at once. The handler is then removed. |

The stream drops the `sender`. It never calls `OnCompleted` or `OnError` on its own, even when the window closes.

The class for these methods is listed with the [generated extension classes](../reference/rpf-reactive.md#generated-extension-classes).

### Every option

The handler type decides the value type.

| Handler | Value | Handler return value |
| --- | --- | --- |
| No parameters, returns nothing | `RxVoid` | None |
| One parameter by value, returns nothing | That parameter | None |
| Sender and arguments by value, returns nothing | The arguments | None |
| Anything else | A tuple of all parameters | The default value |

A single parameter in the last row is sent as itself, not as a tuple. A tuple has unnamed fields when a parameter name cannot be a field name.

No method is written for a handler with an `out` parameter, a pointer, a `ref struct` or a by-reference return.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| The source or element is `null` | `ArgumentNullException` |
| The observer is `null` | `ArgumentNullException` |
| `Dispose` is called twice | The second call does nothing. |
| `Dispose` on another thread | The handler is removed later on the owner's dispatcher. |
| That dispatcher has started to shut down | The handler is not removed. |
| Your code throws | The exception reaches the code that raised the event. |

`ObserveE()` does not check the thread. The event's own `add` accessor decides whether another thread may subscribe.

A static event uses the dispatcher of the thread that subscribed. If that thread has none, `Dispose` removes the handler on the calling thread.

### Performance

- Each `Subscribe` allocates a subscription object, one handler delegate and its captured state.
- Delivery adds no allocation of its own. The arguments object is the one the event raised.
- Tuples and `RxVoid` are value types.

### Extend or replace it

Events that you declare get no generated method. Wrap the event yourself.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

// Gauge is your own control with an ordinary "Overloaded" event.
public static class GaugeEvents
{
    public static IObservable<EventArgs> ObserveOverloaded(this Gauge gauge) =>
        new AnonymousSignal<EventArgs>(observer =>
        {
            EventHandler handler = (_, e) => observer.OnNext(e);
            gauge.Overloaded += handler;
            return new ActionDisposable(() => gauge.Overloaded -= handler);
        });
}
```

This version removes the handler on the thread that calls `Dispose`.

### Differences from WPF

Microsoft's WPF has no `ObserveE()` methods. On `Portable`, `ButtonBase.ObserveClick()` is a method of the class itself. It uses [`ObserveEvent`](portable-only-api.md). Your code calls it the same way on both backends.

### Source

- `src/RPF.Reactive/ObservableEvents.cs`
- `src/RPF.Reactive.Generators/HandlerShape.cs`
- `src/RPF.Reactive.Generators/ObservableSourceWriter.cs`

## See also

- [Observe properties](observe-properties.md)
- [Subscriptions and lifetime](subscriptions-and-lifetime.md)
- [Combine streams](combine-streams.md)
