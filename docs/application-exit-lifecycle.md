# Application Exit lifecycle

`System.Windows.Application.Exit` lets applications finish application-level work and change the final exit code. `protected virtual void OnExit(ExitEventArgs e)` is the overridable event raiser. The implementation follows the retained WPF event-accessor and raiser guidance within RPF's existing shutdown lifecycle; it does not establish full `Application` API or lifecycle parity.

Subscribe on the application's dispatcher thread before running the application:

```csharp
var app = new Application();
app.Exit += (_, e) =>
{
    if (!SavePendingChanges())
    {
        e.ApplicationExitCode = 1;
    }
};
int exitCode = app.Run(new MainWindow());
```

Here `SavePendingChanges` and `MainWindow` are application-provided. `Run` returns the final code after normal shutdown. An external application session exposes the final value through `ApplicationSession.ExitCode`. Changing the code does not cancel shutdown; an exception from a subscriber also does not cancel cleanup.

## Shutdown ordering and failures

An accepted `Shutdown(int)` commits its shutdown flag and requested exit code before attempting to close every registered window. It calls the virtual `OnExit` once after all window-close attempts and before global browser-registry cleanup. The dispatcher remains live during the notification; existing `Run` or session cleanup subsequently completes dispatcher shutdown. RPF retains `Application.Current` and `MainWindow` according to its existing lifecycle.

The event receives the application as sender and one shared `ExitEventArgs` instance initialized with the committed code. The final `ApplicationExitCode` is copied back in a `finally` block, including when an override or subscriber changes it and then throws. Cleanup still proceeds, and the first failure is rethrown: window-close failures precede Exit failures, which precede browser-registry cleanup failures. Ordinary multicast behavior applies, so a throwing subscriber prevents later subscribers from running.

Repeated or callback-reentrant shutdown returns without raising Exit again or replacing the committed code. A presenting browser dialog rejects shutdown during preflight, before shutdown or code commitment, so that rejected attempt raises no Exit notification.

## Overrides and thread ownership

A derived application can override `OnExit` and call `base.OnExit(e)` to notify subscribers. Omitting the base call suppresses that notification. Calling the protected raiser directly only raises the event: it does not initiate `Shutdown`, close windows, commit an exit code, or clean up the browser registry.

Event add/remove, the base `OnExit`, and `Shutdown` verify dispatcher ownership. The base raiser captures the current delegate and passes the original argument through, including null supplied by a derived caller; it does not validate or replace that argument. Normal shutdown supplies non-null arguments. Application uses file-wide nullable-oblivious annotations (`#nullable disable annotations`), with reference-type `?` annotations removed, to align the selected members’ raw nullable metadata with the official reference. These annotation-only changes do not change runtime behavior outside the Exit integration. RPF stores subscribers in a private typed field instead of WPF's general event store.

## Verification scope

[ApplicationExitLifecycleParityV1602](../validation/ApplicationExitLifecycleParityV1602/README.md) retains canonical guidance, an official-reference-compiled consumer, focused test definitions, and a raw metadata projection of `Exit`, `add_Exit`, `remove_Exit`, and `OnExit`. Root verification passed: the strict framework build completed with zero warnings and errors; all 12 focused tests passed with zero skips on .NET 10.0.13; and the official-reference-compiled caller passed against the physical candidate closure. Raw selected-member metadata, including nullable attributes, matched, with all 145 leaf mutations rejected. Coverage over the complete selected accessors, `Shutdown(int)`, and `OnExit` bodies reached 32/32 executable lines and 10/10 branches (100%). These are bounded Exit acceptance results, not whole-Application API parity. The [acceptance record](validation/application-exit-2026-10-17/README.md) retains an independently extracted and verified [evidence archive](validation/application-exit-2026-10-17/evidence.tar.gz) with its [SHA-256 manifest](validation/application-exit-2026-10-17/SHA256SUMS), including superseded failures, final receipts, frozen sources and binary provenance.

This change does not add `Startup`, `SessionEnding`, or operating-system signal integration. Host and browser interface scenarios do not establish native-window or browser-engine behavior, and the fixture is candidate execution against an official-reference-compiled caller rather than Windows-runtime replay.
