# Threading

[Docs](../README.md) > [Fundamentals](README.md) > Threading

**In one line:** the UI thread is the one thread that owns your windows and elements.

Only this thread can change them. Slow work on it freezes the screen. This page shows how to keep it free.

## Keep slow work away from the screen

Use `async` and `await`. After an `await`, your code continues on the UI thread.

```csharp
private async void OnLoadClicked(object sender, RoutedEventArgs e)
{
    Status.Text = "Loading";
    var text = await File.ReadAllTextAsync("notes.txt");
    Editor.Text = text;
    Status.Text = "Ready";
}
```

Run heavy calculations with `Task.Run`:

```csharp
var total = await Task.Run(() => CountWords(text));
```

> [!WARNING]
> **Watch out: blocking can freeze the app for good.** Never block the UI thread with `.Result`, `.Wait()` or `Thread.Sleep`.

## Update the screen from another thread

The dispatcher is the object that runs work on the UI thread, one item at a time. Its type is `Dispatcher`. Code on another thread asks it to run the update.

```csharp
await Dispatcher.InvokeAsync(() => Status.Text = "Done");
```

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
sequenceDiagram
    participant UI as UI thread
    participant Work as Background task
    participant Queue as Dispatcher queue
    UI->>Work: Task.Run
    Work->>Queue: InvokeAsync(update)
    Queue->>UI: run the update
    UI-->>Work: the awaited task completes
```

> [!WARNING]
> **Watch out: no element access from other threads.** Touching an element from another thread throws an `InvalidOperationException`. `CheckAccess` returns `true` when you are on the right thread.

| Method | What it does |
| --- | --- |
| `InvokeAsync` | Queue work and await it. Use this one. |
| `BeginInvoke` | Queue work without waiting. |
| `Invoke` | Queue work and block the caller until it ends. Avoid it in new code. |

`BeginInvoke` and `Invoke` date from before `async` and `await`. RPF supports them because WPF has them. In new code, write `await Dispatcher.InvokeAsync(Refresh)` instead.

## Choose a priority

A dispatcher priority decides which queued work runs first. Higher priorities run first.

```csharp
await Dispatcher.InvokeAsync(ScrollToEnd, DispatcherPriority.Background);
```

| Priority | Use it for |
| --- | --- |
| `Send` | Urgent work, before anything else. |
| `Normal` | The default. |
| `Render` | Work tied to drawing. |
| `Loaded` | Work that needs layout to be finished. |
| `Input` | Work at the same level as user input. |
| `Background` | Work that must not delay input. |
| `ApplicationIdle` | Work for when the app has nothing to do. |

## Run work on a timer

A `DispatcherTimer` raises `Tick` on the UI thread, so you can update elements directly.

```xml
<TextBlock x:Name="ClockText" />
```

```csharp
using System.Windows.Threading;

private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };

public MainWindow()
{
    InitializeComponent();
    _clock.Tick += (_, _) => ClockText.Text = DateTime.Now.ToLongTimeString();
    _clock.Start();
    Closed += (_, _) => _clock.Stop();
}
```

## Catch errors on the UI thread

An unhandled exception on the dispatcher raises `DispatcherUnhandledException` on the application. Set `Handled` only when the app can safely continue.

| How the work was queued | Where an error appears |
| --- | --- |
| `InvokeAsync` | On the awaited task. |
| `BeginInvoke`, `DispatcherTimer` | The dispatcher `UnhandledException` event. |

```csharp
try
{
    await Dispatcher.InvokeAsync(Refresh);
}
catch (InvalidOperationException exception)
{
    Console.Error.WriteLine(exception.Message);
}
```

See [the application](application.md).

## Work reactively

RPF can turn a dispatcher into a [sequencer](../reactive/scheduling.md). This example shows readings on the UI thread.

```csharp
using ReactiveUI.Primitives;
using RPF.Reactive;

var ui = Dispatcher.ToRpfSequencer(DispatcherPriority.Normal);

IDisposable subscription = temperatures
    .ObserveOn(ui)
    .Subscribe(value => Reading.Text = $"{value:0.0}");

subscription.Dispose();
```

`temperatures` is an `IObservable<double>` of your own that may produce values on any thread.

`Dispatcher.ObserveUnhandledException()` streams errors. See [the reactive pages](../reactive/README.md).

## Go deeper

[`Dispatcher`, `DispatcherTimer` and `DispatcherOperation`](../reference/windows-base.md) are listed in the reference.

### How it works

A dispatcher keeps one queue. Higher priority work runs first. Work of equal priority runs in the order it was queued.

`Application.Run` repeats three steps on `Portable`:

```mermaid
%%{init: {"theme": "base", "themeVariables": {"fontFamily": "Roboto, Helvetica, Arial, sans-serif", "fontSize": "15px", "primaryColor": "#DCE9FF", "primaryBorderColor": "#3A7BFF", "primaryTextColor": "#0B2447", "secondaryColor": "#E3F2E8", "secondaryBorderColor": "#7FA88C", "secondaryTextColor": "#12301C", "tertiaryColor": "#F3E5F5", "tertiaryBorderColor": "#7A3DFF", "tertiaryTextColor": "#2E1437", "lineColor": "#7B8699", "textColor": "#1B1F27", "noteBkgColor": "#FFF4D6", "noteBorderColor": "#C9A94F", "noteTextColor": "#3A2A00", "actorBkg": "#DCE9FF", "actorBorder": "#3A7BFF", "actorTextColor": "#0B2447", "signalColor": "#7B8699", "signalTextColor": "#1B1F27", "labelBoxBkgColor": "#F1F3F8", "labelBoxBorderColor": "#A7AEBB", "edgeLabelBackground": "#F7F9FC", "clusterBkg": "#F7F9FC", "clusterBorder": "#C9D1DE"}}}%%
flowchart TB
    Queue(["Run all queued work"]):::vm --> Windows(["Read window events and draw"]):::view
    Windows --> Wait(["Wait for work or a timer"]):::neutral
    Wait --> Queue
classDef view fill:#DCE9FF,stroke:#3A7BFF,color:#0B2447
classDef vm fill:#E3F2E8,stroke:#7FA88C,color:#12301C
classDef neutral fill:#F1F3F8,stroke:#A7AEBB,color:#1B1F27
```

> [!WARNING]
> **Watch out: work that queues itself again freezes the window.** The queue empties before window events are read. This happens at any priority that runs.

Use a `DispatcherTimer` for repeated work. A nested frame, such as `PushFrame` or `ShowDialog`, runs one queued item at a time. On Windows it also handles Win32 messages. It does not read window events itself.

RPF queues its own work too. Layout runs at `Render`, or at `Background` when a long layout pass yields. `Loaded` events use `Loaded`. Animation and `CompositionTarget.Rendering` use 16 millisecond timers at `Render`.

A frozen object, such as a frozen brush, belongs to no dispatcher. Sealed styles and templates do not either. [Freeze](dependency-properties.md#freeze-an-object) an object before you pass it to another thread.

```csharp
var brush = new SolidColorBrush(Colors.Teal);
brush.Freeze();
```

### Every option

Priorities from first to last are `Send`, `Normal`, `DataBind`, `Render`, `Loaded`, `Input`, `Background`, `ContextIdle`, `ApplicationIdle` and `SystemIdle`. Work at `Inactive` waits until you raise its priority.

| Member | Default | Effect |
| --- | --- | --- |
| `Dispatcher.CurrentDispatcher` | | Gets this thread's dispatcher, and creates one if needed. |
| `Dispatcher.FromThread` | | Finds a thread's dispatcher without creating one. |
| `Dispatcher.Yield` | `Background` | Lets higher priority work run, then continues. |
| `Dispatcher.Run`, `PushFrame`, `ExitAllFrames` | | Start and stop a queue loop. |
| `InvokeShutdown`, `BeginInvokeShutdown` | | End the dispatcher. |
| `DisableProcessing` | | Blocks nested queue processing until disposed. |
| `UnhandledException`, `UnhandledExceptionFilter` | | See errors from `BeginInvoke` and timers. |
| `DispatcherTimer` priority | `Background` | The priority of `Tick`. |
| `DispatcherOperation.Priority`, `Abort()` | | Change or cancel queued work. |

### Exceptions and edge cases

| Exception or result | When |
| --- | --- |
| `InvalidOperationException` | A call that needs the owner thread comes from another thread. |
| `InvalidEnumArgumentException` | The priority is `Invalid` or out of range. |
| `TimeoutException` | `Invoke` with a timeout did not start in time. |
| `InvalidOperationException` | `BeginInvoke` runs after shutdown. |
| Aborted operation | `InvokeAsync` runs after shutdown. |

`Invoke` at `Send` on the owner thread runs the callback at once, without the queue.

### Threading

`CheckAccess`, `InvokeAsync`, `BeginInvoke` and `Invoke` work from any thread. You can start, stop and retime a `DispatcherTimer` from any thread.

### Performance

The idle loop sleeps until queued work, a window event or the next timer. A browser control in the app shortens the wait to 1 millisecond. A host that cannot wait for events sleeps 1 millisecond per turn.

### Differences from WPF

- On `Portable`, window input does not pass through the queue at `Input` priority. All runnable queued work runs before RPF reads the next events.
- A `Dispatcher` can be built with a `TimeProvider`, which controls its timers.

### Source

- `src/RPF.WindowsBase/Dispatcher.cs`
- `src/RPF.WindowsBase/Dispatcher.Frames.cs`
- `src/RPF.WindowsBase/DispatcherTimer.cs`
- `src/RPF.PresentationFramework/Application.PresentationLoop.cs`

## See also

- [The application](application.md)
- [Brushes](../graphics/brushes.md)
- [Reactive scheduling](../reactive/scheduling.md)
