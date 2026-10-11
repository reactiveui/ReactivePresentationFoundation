# Window and Application lifecycle

Portable `Window` and `Application` provide owner-thread close and shutdown behavior. A normal `Window.Close()` can be canceled; mandatory application, owner or dispatcher retirement completes cleanup even when cancellation or user callbacks fail. `Closed` and `Unloaded` serve different purposes: a window can finish closing before its deferred unload notifications run.

The combined portable runtime passes 841 presentation, 41 media, 148 Skia and 20 viewport-adapter tests on each of Linux .NET 8–11. The SDK suite passes 226 tests on .NET 10 and 11, with zero warnings/errors/skips in all final builds and suite runs. The final validation record preserves actual source and binary hashes, full test logs and the earlier isolated 820-test foundation phase. These managed lifecycle checks do not establish native OS-window behavior, Windows/macOS execution or complete WPF compatibility.

## Use the owning UI thread

Create and mutate windows, set their owners, call `Show`/`Close`, and call `Application.Shutdown` on the owning dispatcher thread. From a background operation, post a request while that dispatcher is still running:

```csharp
window.Dispatcher.BeginInvoke(() => window.Close());
```

Posting new work after dispatcher shutdown begins is rejected. Cleanup in `ShutdownStarted` must run synchronously on the owner thread; it cannot depend on another queued callback. See [dispatcher shutdown](dispatcher-shutdown.md).

Use the normal SDK entry point to initialize the presentation host. An embedding host must register `PresentationRuntime.HostFactory` before showing windows. The following lifecycle example assumes that initialization has already happened:

```csharp
using System.Windows;
using System.Windows.Controls;

var app = new Application { ShutdownMode = ShutdownMode.OnLastWindowClose };
var closeButton = new Button { Content = "Close" };
var window = new Window { Title = "Lifecycle example", Content = closeButton };
var allowClose = false;

window.Closing += (_, args) => args.Cancel = !allowClose;
closeButton.Click += (_, _) =>
{
    allowClose = true;
    window.Close();
};

var exitCode = app.Run(window);
```

`Application.Current` identifies the real singleton published by its base constructor and returns null before construction. The derived constructor body can observe that instance, while field initializers that execute before the base constructor cannot assume it exists. Derived state may still be incomplete. Run/SDK activation after construction notifies resources once. The optional construction scope owns only its actually base-constructed instance and cleans it on a later factory/constructor failure; see [construction lifetime](application-construction-lifetime.md).

## Normal close and mandatory shutdown

During an ordinary `Window.Close`, `Closing` can set `Cancel = true`. Cancellation leaves that window visible, loaded and owned, with its host intact. If a Closing handler throws before close is accepted, the ordinary request does not become an accepted close. Handle that failure or try a later deliberate request.

Once close is accepted, the window cannot reopen. Its owned windows are closed, ownership is cleared, its host is disposed, presentation is disconnected, Closed is attempted, and application registration is removed. A failure in one accepted-close step does not prevent the remaining mandatory cleanup from being attempted. Later failures do not replace the first original exception. Calling Close again does not repeat completed host disposal or Closed notifications.

`Application.Shutdown(exitCode)` closes every window registered with that application even if an earlier window's Closing, Closed or host cleanup throws. It records the requested exit code before closing windows and does not honor close cancellation. The first original failure is rethrown after remaining registered windows have been attempted. Reentrant or repeated shutdown does not restart that work.

The same mandatory policy applies when a window's owner closes or the owning dispatcher retires. Closing an owner closes its owned windows without requiring them to accept another cancellable Closing request. Assign an Owner only on the owning thread, after the owner has been shown; ownership cycles and assigning a window whose close has already been accepted as an owner or owned window are rejected. Do not reattach a window from its Closed callback.

| ShutdownMode | When an activated application requests shutdown |
| --- | --- |
| OnLastWindowClose | After its last registered window closes; this is the default |
| OnMainWindowClose | After its designated MainWindow closes |
| OnExplicitShutdown | When application code calls Shutdown |

For explicit lifetime, set OnExplicitShutdown and make the request on the UI thread, for example from a button callback:

```csharp
exitButton.Click += (_, _) => app.Shutdown(0);
```

Both `Application.Run()` and `Run(window)` reject a foreign-thread call before changing MainWindow, installing a synchronization context, pumping queued work or starting cleanup. The caller's unrelated windows and dispatcher remain live.

Application.Run restores the caller's synchronization context and attempts application/window and dispatcher cleanup when its message loop fails. The original preparation, show or pump failure remains the one propagated if cleanup also fails. A thrown close/shutdown exception therefore does not imply that its remaining windows or hosts were left open. A host implementation is still responsible for honoring its own Dispose contract; the runtime can attempt disposal and preserve its failure, but cannot guarantee release inside a broken host.

## Windows shown before application activation

A Window can acquire a host before an Application has been activated, provided its presentation host factory and owner dispatcher are already available. Its host remains tied to that dispatcher and is retired at dispatcher shutdown even if it was never registered in Application.Windows. Dispatcher retirement disposes the host without raising Closing or Closed, as WPF does when HwndSource disposal detaches the Window before WM_DESTROY (Window.OnSourceWindowDisposed and WmDestroy skip the Closed event); only an explicit Close or Application.Shutdown raises them. Application.Shutdown itself visits its registered windows; standalone windows still need explicit Close or owner-dispatcher retirement.

Dispatcher lifetime registration does not independently keep a Window's visual tree alive. If the window is otherwise collectible while its host survives, owner-dispatcher shutdown still attempts that host's disposal once. Explicit references held by an application, host or event subscriber retain their usual lifetime. Ordinary close detaches its dispatcher cleanup registration, so that registration does not retain a closed tree or tooltip target. This is a cleanup backstop, not a substitute for explicitly closing windows.

Show is rejected after close or dispatcher retirement. Reentrant Show while a host is being created does not acquire a second host. If layout or host creation callbacks retire the owner before attachment, the returned host is disposed and is not shown. A Show failure is preserved even if subsequent cleanup also fails.

## Loaded, Unloaded and media retirement

Normal presentation detachment and close defer Unloaded until the dispatcher processes the pending lifetime transition. Closed can therefore run while IsLoaded remains true. Use Closed for completion of the window close and Unloaded for leaving the presentation tree; do not require one synchronous callback order for both.

Before unloading notifications run, the affected elements' IsLoaded state is committed to false. Each element's Unloaded notification is attempted in parent-first order. A failure on one element does not skip attempts on later elements; the first failure is propagated after those attempts. This does not promise that every handler attached to a single event runs after another handler throws.

Pending unloads are completed when their owner dispatcher starts shutting down, before queue cancellation can discard them. A previously detached loaded subtree is included in that retirement. If an Unloaded callback itself starts shutdown and throws, notification attempts for the remaining affected elements still continue. Detaching during shutdown performs retirement without posting new work to the stopped dispatcher. Remaining Loaded notifications from an earlier transition are not delivered after retirement starts.

Reconnecting an element to the same presentation parent before its deferred unload completes cancels that stale unload. A captured old callback cannot unload the reconnected tree a second time. The tree still unloads when its actual window or dispatcher later retires; this cancellation does not make it immune to shutdown.

These transitions also reach real MediaElement session ownership. With `UnloadedBehavior = Close`, pending or already executing unloads start retiring the media session even when an earlier parent unload handler throws or requests dispatcher shutdown. Media elements using other policies retain those policy semantics; the [media guide](media-controls.md) describes manual transport and default loaded Play/unloaded Close. Asynchronous provider retirement and independent frame leases retain their normal lifetime: unloading does not force-free a frame held by another owner.

## Validation scope

The final receipt records the exact published source/fixture hashes and completed combined matrix; the historical foundation receipt remains separate and unchanged. Scenarios cover both Run overloads on genuinely distinct owner threads, normal cancellation, accepted-close callback failures, all registered hosts, first-exception identity, shutdown reentrancy, illegal reparenting, pre-activation hosts, weak ownership, pending/detached/reconnected unloads and actual media-session retirement. No lifecycle test is described as a native OS-window or device-output proof, and no type is marked completely compatible by these fixes.

Verified on Linux. Not verified on Windows or macOS.
