# Subscriptions and lifetime

[Docs](../README.md) > [Reactive](README.md) > Subscriptions and lifetime

**In one line:** Dispose each subscription when the window or control that owns it is finished.

A subscription is the `IDisposable` that [`Subscribe`](observables-in-five-minutes.md) returns. It stays active until you dispose it.

## Dispose a subscription

Call `Dispose` to end a subscription.

```csharp
using ReactiveUI.Primitives;
using System.Windows.Controls.Primitives;

IDisposable subscription = slider.ObserveValue()
    .Subscribe(value => label.Text = $"{value:0}");

subscription.Dispose();
```

Each subscription adds one handler. The control holds that handler, which leads to your lambda, until you dispose the subscription. Disposing it removes the handler. Calling `Dispose` twice is safe.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
sequenceDiagram
    participant Code as Your code
    participant Subscription
    participant Source as The control
    Code->>Subscription: Subscribe
    Subscription->>Source: Add one handler
    Source-->>Subscription: A change happens
    Subscription-->>Code: Run your lambda
    Code->>Subscription: Dispose
    Subscription->>Source: Remove the handler
```

## Group subscriptions

A `MultipleDisposable` is a list of subscriptions that you dispose together. `DisposeWith` adds a subscription to it.

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** It throws `MissingMethodException` when the app runs. Add the subscription to the group with `Add` instead:
>
> ```csharp
> _subscriptions.Add(nameBox.ObserveText()
>     .Subscribe(text => preview.Text = text));
> ```

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

private readonly MultipleDisposable _subscriptions = new();
```

```csharp
nameBox.ObserveText()
    .Subscribe(text => preview.Text = text)
    .DisposeWith(_subscriptions);
```

`MultipleDisposable` has two ways to clean up:

| Method | Effect | Use it when |
| --- | --- | --- |
| `Clear()` | Disposes everything in the group. You can add more later. | The object can come back, such as a control that is loaded again. |
| `Dispose()` | Disposes everything. Anything added later is disposed at once. | The object is finished for good. |

## Subscribe in a window

Subscribe in the constructor, after `InitializeComponent`. Dispose when the window closes.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;
using System.Windows.Controls;

public partial class MainWindow : Window
{
    private readonly MultipleDisposable _subscriptions = new();

    public MainWindow()
    {
        InitializeComponent();
        NameBox.ObserveText()
            .Subscribe(text => Title = $"Editing {text}")
            .DisposeWith(_subscriptions);
    }

    protected override void OnClosed(EventArgs e)
    {
        _subscriptions.Dispose();
        base.OnClosed(e);
    }
}
```

## Subscribe in a user control

A user control is a control that you build from other controls. It can be removed from the screen and added again.

WPF raises `Loaded` when the control is ready on screen. It raises `Unloaded` when the control is removed. Subscribe in `Loaded` and clear in `Unloaded`.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

public partial class ClockPanel : UserControl
{
    private readonly MultipleDisposable _subscriptions = new();

    public ClockPanel()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _subscriptions.Clear();
        Volume.ObserveValue()
            .Subscribe(value => Readout.Text = $"{value:0}")
            .DisposeWith(_subscriptions);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => _subscriptions.Clear();
}
```

`Clear` at the start of `OnLoaded` stops you subscribing twice if `Loaded` runs again.

## Call from the UI thread

> [!NOTE]
> **Stay on the UI thread.** Call `ObserveX()`, `Subscribe` and `Dispose` on the [UI thread](../fundamentals/threading.md).

Values arrive on the thread that raises the change. For controls, that is the UI thread. See [Scheduling](scheduling.md) to move work there.

## Avoid memory leaks

A memory leak is memory that your app no longer needs but .NET cannot free. A subscription holds your lambda, and your lambda often holds your window.

If the source lives as long as your window, nothing leaks. A window that observes its own text box is such a case. Dispose anyway, so the habit is in place.

> [!WARNING]
> **Watch out: a long-lived source leaks.** Leaks happen when the source lives longer than the listener. Dispose the subscription when the listener is finished.

The risk depends on the source:

| Source | Risk |
| --- | --- |
| A control inside the same window | Low. Both are freed together. |
| The main window, the application or a shared object | High. It keeps your window alive. |
| A static event such as `ComponentDispatcher.ObserveThreadIdle()` | Very high. It lasts until the app ends. |

After you dispose an event subscription, it no longer holds the source.

## Dispose from another thread

> [!WARNING]
> **Watch out: `WindowsWpf` can throw.** On that backend, disposing a property subscription on another thread throws `InvalidOperationException`.

Avoid disposing from another thread. If it happens, the result depends on what you observed.

| Subscription | Result on another thread |
| --- | --- |
| Event | Values stop at once. The handler is removed later, on the thread that owns the source. |
| Static event | Values stop at once. The handler is removed on the thread that subscribed. |
| Property, portable backend | The subscription stops. |
| Property, `WindowsWpf` backend | `Dispose` throws `InvalidOperationException`. |

## Go deeper

### How it works

The diagram above shows an event subscription. A property subscription attaches in a different way, described in [observe properties](observe-properties.md).

| Subscription | What holds your code |
| --- | --- |
| Event | The event's handler list |
| Property, `Portable` | The subscriber array of the object |
| Property, `WindowsWpf` | A private object bound to the property |

Keep the `IDisposable` in every case. It is the only way to detach.

A disposed event or property subscription drops its reference to the source. The object that a lambda `Subscribe` returns can still hold your lambda. Release that object too if the lambda captures something large.

### Every option

| `MultipleDisposable` member | Effect |
| --- | --- |
| `Add(item)` | Adds an item. A disposed group disposes it at once. |
| `Remove(item)` | Removes the item and disposes it. |
| `Clear()` | Disposes all items. The group stays usable. |
| `Dispose()` | Disposes all items and closes the group. |
| `Count`, `IsDisposed` | Report the state of the group. |

`DisposeWith` runs after `Subscribe`. So a property subscriber gets its first value even when the group is already disposed.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| `Dispose` is called twice | Safe. The second call does nothing. |
| `WindowsWpf`: property `Dispose` on the wrong thread | `InvalidOperationException` |
| Event `Dispose` after dispatcher shutdown started, on another thread | The handler stays attached. |
| The source never raises again | The handler still stays until you dispose. |

> [!WARNING]
> **Watch out: a failed `Dispose` cannot be retried.** On `WindowsWpf`, a second call on the right thread does nothing, so the binding stays.

### Threading

| Call | `Portable` | `WindowsWpf` |
| --- | --- | --- |
| Property `Subscribe` | Owner thread only | Owner thread only |
| Property `Dispose` | Any thread | Owner thread only |
| Event `Dispose` | Any thread | Any thread |

Event values stop as soon as `Dispose` is called, on any thread. A callback that is already running still finishes.

### Source

- `src/RPF.Reactive/ObservableEvents.cs`
- `src/RPF.Reactive/ObservableProperties.cs`
- `src/RPF.Reactive/DependencyObjectExtensions.cs`

## See also

- [Observables in five minutes](observables-in-five-minutes.md)
- [Scheduling](scheduling.md)
- [Threading](../fundamentals/threading.md)
