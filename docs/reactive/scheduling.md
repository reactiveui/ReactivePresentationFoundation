# Scheduling

[Docs](../README.md) > [Reactive](README.md) > Scheduling

**In one line:** Scheduling sends work to the UI thread, so background results can update your window.


> [!NOTE]
> **Change controls on the UI thread.** No other thread can change them.

Every control has a `Dispatcher` property, which holds its [dispatcher](../fundamentals/threading.md).

## Get a sequencer for the user interface

A sequencer is an object that decides when and on which thread work runs. [ReactiveUI.Primitives](observables-in-five-minutes.md) calls its interface `ISequencer`. `ToRpfSequencer` makes one from a dispatcher.

```csharp
using ReactiveUI.Primitives.Concurrency;
using RPF.Reactive;
using System.Windows.Threading;

ISequencer ui = Dispatcher.ToRpfSequencer(DispatcherPriority.Normal);
```

A dispatcher priority says how urgent the work is. `Normal` suits most updates. `Background` lets input and drawing go first. `ToRpfSequencer()` with no argument uses `Normal`.

## Run work on the user interface thread

```csharp
using ReactiveUI.Primitives.Concurrency;

ui.Schedule(() => Status.Text = "Ready");
```

`Schedule` queues the work and returns at once. You can also add a delay.

```csharp
IDisposable pending = ui.Schedule(
    TimeSpan.FromSeconds(3),
    () => Status.Text = string.Empty);

// Cancel the work if it has not run yet.
pending.Dispose();
```

Work does not run after the dispatcher starts to shut down.

## Bring a background result back

Slow work on the user interface thread freezes the window. For one result, `await Task.Run(...)` in an `async` event handler is simplest, because it returns to that thread for you. See [threading](../fundamentals/threading.md).

When the result feeds an [observable](observables-in-five-minutes.md), move it back with `ObserveOn`. [`Signal.FromAsync`](combine-streams.md) makes an observable from a task.

```csharp
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;
using RPF.Reactive;

var ui = Dispatcher.ToRpfSequencer();

Signal.FromAsync(token => Task.Run(() => CountPrimes(2_000_000, token), token))
    .ObserveOn(ui)
    .Subscribe(
        count => Status.Text = $"Found {count} primes",
        error => Status.Text = error.Message)
    .DisposeWith(_subscriptions);
```

> [!IMPORTANT]
> **Limit: `DisposeWith` throws on the `Portable` backend.** Use `Add` there instead, as [Subscriptions and lifetime](subscriptions-and-lifetime.md) shows.

```csharp
private static int CountPrimes(int limit, CancellationToken token)
{
    var count = 0;
    for (var candidate = 2; candidate < limit; candidate++)
    {
        token.ThrowIfCancellationRequested();
        var prime = true;
        for (var divisor = 2; divisor <= candidate / divisor; divisor++)
        {
            if (candidate % divisor == 0)
            {
                prime = false;
                break;
            }
        }

        if (prime)
        {
            count++;
        }
    }

    return count;
}
```

The steps are:

1. `Task.Run` does the work on a background thread.
2. `Signal.FromAsync` turns the task into an observable.
3. `ObserveOn(ui)` moves the result to the user interface thread.
4. The first lambda shows the result. The second shows an error.

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
sequenceDiagram
    participant UI as User interface thread
    participant Sequencer as Sequencer (ui)
    participant Worker as Background thread
    UI->>Worker: Subscribe starts Task.Run
    Note over Worker: CountPrimes runs
    Worker->>Sequencer: ObserveOn(ui) hands over the count
    Sequencer->>UI: Queue it on the dispatcher
    Note over UI: Set Status.Text
```

If you dispose the subscription before the work ends, the token is canceled. Here `_subscriptions` is a group of subscriptions. See [Subscriptions and lifetime](subscriptions-and-lifetime.md).

> [!WARNING]
> **Watch out: blocking freezes the window.** Never wait for a task with `.Result` or `.Wait()` on the user interface thread. The window can stay frozen.

## Delay work on the user interface thread

[Operators](observables-in-five-minutes.md) that use time accept a sequencer. Pass `ui` so the next step runs on the user interface thread.

```csharp
Query.ObserveText()
    .Calm(TimeSpan.FromMilliseconds(300), ui)
    .Subscribe(text => Status.Text = text);
```

> [!WARNING]
> **Watch out: pass the sequencer to `Calm`.** Without it, `Calm` sends its value on a background thread. Changing a control there throws `InvalidOperationException`.

## Go deeper

### How it works

`ToRpfSequencer` is in [`DispatcherExtensions`](../reference/rpf-reactive.md#rpfreactive-namespace). It works on both [backends](../getting-started/backends-and-platforms.md), so you can share the code. Each call creates a new sequencer object.

| Work | `Portable` | `WindowsWpf` |
| --- | --- | --- |
| Sequencer class | [`DispatcherSequencer`](../reference/windows-base.md) | An internal `NativeDispatcherSequencer` |
| Run now | `BeginInvoke` at your priority | `BeginInvoke` at your priority |
| Run later | The dispatcher's own timed queue | A `DispatcherTimer` on that dispatcher |
| Clock | The dispatcher's `TimeProvider` | The system clock |

Work is always queued. It never runs inline, even when you are already on the right thread.

On `WindowsWpf`, delayed work first queues onto the dispatcher and then starts a timer. A very long delay is split into several timer intervals. The timer stops if the dispatcher starts to shut down.

`ObserveOn(ui)` puts each value in a queue and drains the queue on the sequencer.

### Exceptions and edge cases

| Case | Result |
| --- | --- |
| The dispatcher or work item is `null` | `ArgumentNullException` |
| The priority is `Invalid` or out of range | `ArgumentOutOfRangeException` |
| The delay has already passed | The work is queued to run as soon as possible. |

### Threading

You can call `Schedule` from any thread. The work runs on the dispatcher's thread. That makes a sequencer a safe way back from a background thread.

### Differences from WPF

Microsoft's WPF has no `ISequencer`. The `Portable` backend also adds its own methods, listed in [Portable-only API](portable-only-api.md).

### Source

- `src/RPF.Reactive/DispatcherExtensions.cs`
- `src/RPF.Reactive/NativeDispatcherSequencer.cs`
- `src/RPF.WindowsBase/DispatcherSequencer.cs`

## See also

- [Combine streams](combine-streams.md)
- [Subscriptions and lifetime](subscriptions-and-lifetime.md)
- [Threading](../fundamentals/threading.md)
