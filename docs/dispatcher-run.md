# Dispatcher.Run

`Dispatcher.Run()` runs a new default `DispatcherFrame` on the current thread's
`Dispatcher.CurrentDispatcher`. The implementation added in `d2e49cfc` delegates
to `PushFrame(new())`; it enters the existing managed frame loop, processes queued
callbacks at dispatcher priorities, promotes due operations, and waits for more
work when idle. An empty queue does not make `Run` return.

```csharp
var dispatcher = Dispatcher.CurrentDispatcher;
dispatcher.BeginInvoke(
    DispatcherPriority.Normal,
    new Action(() =>
    {
        // Work runs on this dispatcher owner.
        Dispatcher.ExitAllFrames();
    }));
Dispatcher.Run();
```

Queue work on `CurrentDispatcher`, since separately constructed RPF dispatcher
instances have separate queues. A foreign thread can queue work to wake the
owner's waiting frame. Call `ExitAllFrames` on the owner, typically in a queued
callback: calling it on another thread targets that thread's dispatcher.

## Exit, shutdown and reentry

The default frame cooperates with `ExitAllFrames()` and dispatcher shutdown.
An exit request unwinds nested cooperative frames, including nested `Run` calls.
The request clears when the outermost frame returns, permitting a later `Run`.
Calling `ExitAllFrames` outside an active frame has no lasting effect. Work left
in the queue remains available after an ordinary frame exit.

Shutdown stops the default frame, cancels pending work through the existing
shutdown machinery, and prevents another `Run` after shutdown finishes.
An active `DisableProcessing()` scope rejects `Run` with
`InvalidOperationException` before it executes queued work; disposing the scope
restores entry. See [processing scopes](dispatcher-processing.md).

Callbacks use the existing dispatcher exception route. A handled callback failure
allows later work to run. An unhandled callback failure propagates out of `Run`;
the frame restores the surrounding pump state so a later frame can run.
Explicit frames support nesting, including entry during an ordinary pump.
See [dispatcher frames](dispatcher-frames.md) for frame ownership and opt-out
continuation policy; `Run` always creates a default cooperative frame.

## Evidence and limits

The [focused validation](../validation/DispatcherRun/README.md) retains seven
passing tests for queued execution/reentry, nested exit/reentry, shutdown,
processing suppression, unhandled failure recovery, handled failure continuation,
and foreign queued work. Coverage selects the entire new wrapper file:
**1/1 executable lines**, **0/0 branches (N/A)**. This does not measure the whole
inherited frame implementation.

Public declaration and nullable metadata match the exact
`Microsoft.WindowsDesktop.App.Ref` **10.0.13** WindowsBase reference, normalizing
explicit nullable context zero to the reference's implicit oblivious context.
A caller compiled against those genuine WPF references runs unchanged through
the actual WindowsBase façade and RPF implementation, executes two callbacks,
exits, and reenters. Its pre/post hashes match.

The public [dotnet/wpf v10.0.0 Run source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/Threading/Dispatcher.cs#L286-L289)
was inspected as a source cross-check: its body calls
`PushFrame(new DispatcherFrame())`. This source reading is separate from the
10.0.13 reference metadata check. Official native dispatcher execution requires
`user32.dll`, unavailable in this Linux environment. The receipts establish
managed RPF behavior and binary caller compatibility, not official runtime
equivalence. Native Windows messages, COM pumping, synchronization-context
installation and dispatcher hooks remain outside this managed policy.
