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

Here `SavePendingChanges` is application-provided. Subscribing on a Unix desktop starts listening for `SIGHUP` and `SIGTERM`, and removing the last handler stops it. A derived application can expose the protected raiser for its own notification path.

## Delivery and cancellation

The base raiser captures the current delegate and invokes it with the application as sender and the original argument reference. Handlers run in subscription order and share the same argument, including its inherited `Cancel` property. A later handler observes earlier changes and can reset cancellation. The raiser neither inspects cancellation nor starts application or dispatcher shutdown.

Ordinary multicast behavior applies: duplicate subscriptions produce duplicate calls, removal removes one matching occurrence, and removing an absent handler has no effect. Removing a handler during delivery affects subsequent raises; the captured invocation list still completes unless a handler throws. A subscriber exception propagates unchanged and prevents later handlers from running.

The retained WPF source has a separate native `WmQueryEndSession` hook. That hook creates arguments from the operating-system reason, calls `OnSessionEnding`, checks `Cancel`, and calls `Shutdown` if cancellation is false. Those actions belong to the native hook, not the protected raiser. The platform hooks do the same: `PresentationRuntime.NotifySessionEnding` raises the event, shuts the application down when nothing cancels, and returns false when a handler canceled. The Windows host calls it for `WM_QUERYENDSESSION`, and on Unix desktops the framework takes `SIGHUP` (logoff) and `SIGTERM` (shutdown) while a handler is subscribed; see [small-parity-fixes.md](small-parity-fixes.md). macOS Apple events are not used.

## Overrides and thread ownership

A derived application can override `OnSessionEnding` and call `base.OnSessionEnding(e)` to notify subscribers. Omitting the base call suppresses that delivery. The ownership check is in the base implementation; an override that omits base controls its own behavior.

Event add/remove and the base raiser call `VerifyAccess` before accessing subscribers, including when no subscribers exist or a null handler is supplied. Foreign-thread calls are rejected with `InvalidOperationException`. Null handlers otherwise have normal delegate-combination behavior. The base raiser passes a null argument supplied by a derived caller through unchanged; it does not validate or replace it.

The partial uses nullable-oblivious annotations for its member declarations. RPF stores subscribers in a private typed delegate field instead of WPF's general event store. Raw selected-member metadata matches official WPF 10.0.13, including nullable encodings.

## Verification scope

[ApplicationSessionEndingParityV1631](../validation/ApplicationSessionEndingParityV1631/README.md) retains canonical guidance, an official-reference consumer fixture, six focused test definitions, and a raw member metadata extractor. The existing argument and delegate contracts are documented by [SessionEndingCancelEventArgsParityV1572](../validation/SessionEndingCancelEventArgsParityV1572/README.md).

The accepted actor1642 passes strict framework compilation (0 warnings, 0 errors), six focused tests, and the official-reference-compiled caller against the physical candidate closure on Linux with actual .NET 10.0.13. Raw selected-member metadata matches, and all 145 leaf mutations are rejected. Coverage of the complete new partial is 10/10 executable lines and 2/2 branches (100% each), passing the 98% gates. The six producer module/PDB pairs and 1,112 source documents are verified. See the [acceptance receipts](validation/application-session-ending-2026-10-17/README.md). Candidate execution of an official-reference-compiled caller would not establish official Windows-runtime replay or native notification behavior.

Verified on Linux. Not verified on Windows or macOS.
