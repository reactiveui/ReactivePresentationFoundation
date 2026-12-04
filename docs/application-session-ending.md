# Application SessionEnding notification

The accepted `System.Windows.Application.SessionEnding` event has explicit add/remove accessors and a `protected virtual void OnSessionEnding(SessionEndingCancelEventArgs e)` event raiser. It follows the retained WPF accessor and raiser guidance; the bounded contract is verified. This does not establish full `Application` lifecycle parity.

Subscribe on the application's dispatcher thread:

```csharp
var app = new Application();
app.SessionEnding += (_, e) =>
{
    if (!SavePendingChanges())
    {
        e.Cancel = true;
    }
};
```

Here `SavePendingChanges` is application-provided. Subscribing starts listening for the end of the session, and removing the last handler stops it. On a Unix desktop that means `SIGHUP` and `SIGTERM`, and where the platform host installed an `ISessionEndingBackend` (`PresentationRuntime.SessionEndingBackend`, set by the Linux host) the session sources described below. A derived application can expose the protected raiser for its own notification path.

## Delivery and cancellation

The base raiser captures the current delegate and invokes it with the application as sender and the original argument reference. Handlers run in subscription order and share the same argument, including its inherited `Cancel` property. A later handler observes earlier changes and can reset cancellation. The raiser neither inspects cancellation nor starts application or dispatcher shutdown.

Ordinary multicast behavior applies: duplicate subscriptions produce duplicate calls, removal removes one matching occurrence, and removing an absent handler has no effect. Removing a handler during delivery affects subsequent raises; the captured invocation list still completes unless a handler throws. A subscriber exception propagates unchanged and prevents later handlers from running.

The retained WPF source has a separate native `WmQueryEndSession` hook. That hook creates arguments from the operating-system reason, calls `OnSessionEnding`, checks `Cancel`, and calls `Shutdown` if cancellation is false. Those actions belong to the native hook, not the protected raiser. The platform hooks do the same: `PresentationRuntime.NotifySessionEnding` raises the event, shuts the application down when nothing cancels, and returns false when a handler canceled. The Windows host calls it for `WM_QUERYENDSESSION`, the macOS host for `applicationShouldTerminate:`, the Linux host for the messages of the login manager and the session manager, and on Unix desktops the framework takes `SIGHUP` (logoff) and `SIGTERM` (shutdown) while a handler is subscribed; see [small-parity-fixes.md](small-parity-fixes.md).

## macOS

The application delegate that the host attaches (unless the host application set a delegate of its own) answers `applicationShouldTerminate:`. It raises `SessionEnding` through `PresentationRuntime.NotifySessionEnding` and replies `NSTerminateCancel` when a handler canceled, otherwise `NSTerminateNow` after the application shut down. The reason is `Shutdown` when the workspace sent `NSWorkspaceWillPowerOffNotification` since the last answer, which it does for a shutdown and a restart, and `Logoff` otherwise. The mapping (`MacSessionEndQuery`) compiles on every platform and is tested on Linux. macOS also asks the delegate when the user quits the application with Command-Q; that quit is reported as a logoff, because AppKit gives the delegate no way to tell them apart.

## Linux

While a handler is subscribed the Linux host listens on two buses and raises the event once for one end of the session.

- The login manager (`org.freedesktop.login1` on the system bus): a delay inhibitor of type `shutdown` is taken, `PrepareForShutdown(true)` raises the event with the reason `Shutdown` and then releases the inhibitor, and `PrepareForShutdown(false)` takes it again. The login manager does not wait for an answer, so a handler that cancels cannot stop the shutdown; the inhibitor only gives the handlers time to run. A sleep inhibitor is not taken, because nothing handles the sleep and it would delay every suspend.
- The session manager of GNOME (`org.gnome.SessionManager` on the session bus): the application registers as a client, `QueryEndSession` raises the event with the reason `Logoff` (`Shutdown` if the login manager announced one first) and the answer to `EndSessionResponse` is false with a reason when a handler canceled; `EndSession` is answered as ready and `CancelEndSession` starts over. A query that was already answered is not raised again.
- KDE Plasma offers no query that a client can answer on D-Bus (its session manager speaks XSMP and signals only `logoutCanceled`), so a KDE session is covered by the login manager and the signals only.

A desktop without either service is left to `SIGHUP` and `SIGTERM`. The application is asked on its dispatcher and has ten seconds to answer, after which the end of the session is not held back.

## Not verified

The macOS delegate (compiled only with the macOS workload, which was not installed where this was written), the Windows path and the real login manager and session manager of a desktop were not run. The Linux transport is tested against a private bus daemon that serves a fake login manager (including the inhibitor file descriptor) and a fake session manager.

## Overrides and thread ownership

A derived application can override `OnSessionEnding` and call `base.OnSessionEnding(e)` to notify subscribers. Omitting the base call suppresses that delivery. The ownership check is in the base implementation; an override that omits base controls its own behavior.

Event add/remove and the base raiser call `VerifyAccess` before accessing subscribers, including when no subscribers exist or a null handler is supplied. Foreign-thread calls are rejected with `InvalidOperationException`. Null handlers otherwise have normal delegate-combination behavior. The base raiser passes a null argument supplied by a derived caller through unchanged; it does not validate or replace it.

The partial uses nullable-oblivious annotations for its member declarations. RPF stores subscribers in a private typed delegate field instead of WPF's general event store. Raw selected-member metadata matches official WPF 10.0.13, including nullable encodings.

## Verification scope

[ApplicationSessionEndingParityV1631](../validation/COHORTS.md) retains canonical guidance, an official-reference consumer fixture, six focused test definitions, and a raw member metadata extractor. The existing argument and delegate contracts are documented by [SessionEndingCancelEventArgsParityV1572](../validation/COHORTS.md).

The accepted actor1642 passes strict framework compilation (0 warnings, 0 errors), six focused tests, and the official-reference-compiled caller against the physical candidate closure on Linux with actual .NET 10.0.13. Raw selected-member metadata matches, and all 145 leaf mutations are rejected. Coverage of the complete new partial is 10/10 executable lines and 2/2 branches (100% each), passing the 98% gates. The six producer module/PDB pairs and 1,112 source documents are verified. See the [acceptance receipts](validation/application-session-ending-2026-10-17/README.md). Candidate execution of an official-reference-compiled caller would not establish official Windows-runtime replay or native notification behavior.

Verified on Linux. Not verified on Windows or macOS.
