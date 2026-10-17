# Application host admission and deferred startup

Choose one host for each `Application`: blocking `Run()` / `Run(window)`, or `PresentationRuntime.StartExternalApplication(app)` with an external frame loop. Both use the application's creating dispatcher. A foreign-thread call, a shut-down application or dispatcher, and a second host attempt are rejected before the caller's synchronization context changes. A rejected foreign call does not consume admission. Once admitted, the application cannot be hosted again, including after startup fails or the session is disposed. Activation alone does not consume this host admission.

Admission installs a `DispatcherSynchronizationContext` before publishing the application and notifying activation resource observers. Startup window resolution is then queued through `Dispatcher.BeginInvoke` at `DispatcherPriority.Send`; it does not run inline. With external hosting, `StartExternalApplication` returns with the application activated and the context installed, but startup resolution and `Show()` await the first `Pump()`. With blocking hosting, the first dispatcher pass inside `Run` performs that work.

The queued callback uses the then-current `MainWindow`, or resolves the then-current `StartupUri` through `RegisterPage` when no main window is available. `Run(window)` uses its explicitly supplied window as the show target: it assigns that window to `MainWindow` only if no main is already assigned. An existing, different `MainWindow` remains the main window while the explicit window is shown. Assignment alone neither shows nor registers a window.

`Run()` and `Run(null)` also support headless startup: no window or URI is required. A headless host stays alive until shutdown is requested. This bounded example queues its own shutdown and returns the requested exit code without a presentation host factory:

```csharp
using System;
using System.Windows;

var app = new Application();
_ = app.Dispatcher.BeginInvoke(new Action(() => app.Shutdown(7)));
int exitCode = app.Run(); // Run(null) has the same headless behavior.
```

An external host must call `Pump`, `Shutdown` and `Dispose` on that same owner thread. This headless example bounds the frame loop, runs a callback, and requests shutdown in that callback:

```csharp
using System;
using System.Windows;
using RPF.Presentation;

var app = new Application();
using var session = PresentationRuntime.StartExternalApplication(app);
bool callbackRan = false;
_ = session.Dispatcher.BeginInvoke(new Action(() =>
{
    callbackRan = true;
    session.Shutdown(7);
}));

for (int frame = 0; frame < 4; frame++)
{
    if (!session.Pump())
    {
        break;
    }
}

int exitCode = session.ExitCode;
```

For a windowed external application, configure the platform's `PresentationRuntime.HostFactory` and assign `MainWindow` or register a startup page before starting. Pump once before reading shown-window host state, assigning that window as a visible owner, or testing shown-window close policy. Do not insert an extra frame blindly into code whose callback order or exact frame counts matter. A registered URI is matched using its exact `OriginalString`; this is a compiled-page factory mapping, not general WPF pack-URI loading.

Startup factory and `Show` errors surface from the first external `Pump`, rather than from `StartExternalApplication`. Activation or scheduling failures can still surface directly from start. A closed startup window is rejected when deferred `Show` runs. Shutdown before startup dispatch skips resolution and showing; shutdown inside the startup factory also prevents `Show`. If a dispatcher callback shuts down the application, that frame skips browser/window pumping.

On failure, the host preserves the first exception while attempting independent shutdown and dispatcher cleanup. Blocking `Run` restores its previous synchronization context before cleanup. External session disposal restores the captured previous context when the current context is still the session's own context, preserving a replacement installed by the caller. An active browser dialog can veto disposal before disposal commits; a failing `Pump` still preserves its original exception, and the session can be disposed after the dialog finishes. See the [exit lifecycle](application-exit-lifecycle.md) and [construction lifetime](application-construction-lifetime.md) for their separate ownership boundaries.

This is a managed host-admission foundation. It does not add the remaining `Application.Startup` event, establish native operating-system execution, or claim full WPF application/URI parity. The [focused fixture](../validation/ApplicationHostAdmissionParityV1662/README.md) and [dated evidence dossier](validation/application-host-admission-2026-10-17/README.md) record the accepted Linux/.NET 10.0.13 result: 79 tests passed, none skipped, and 108/108 executable lines plus 52/52 branches covered across complete changed methods and generated lambdas. These include actual dispatcher and browser-registry cases alongside managed host seams. This internal foundation mostly preserves the existing public Run contract; public metadata is unchanged and no new raw API projection or whole-Application parity is claimed.
