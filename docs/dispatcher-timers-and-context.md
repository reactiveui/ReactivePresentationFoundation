# Dispatcher timers, synchronization context and compatibility switches

This page describes how `DispatcherTimer`, `DispatcherSynchronizationContext` and the compatibility preference classes behave in RPF, and where the framework reads each switch.

## DispatcherTimer

- A timer may be created, started, stopped and reconfigured (`Start`, `Stop`, `IsEnabled`, `Interval`, `Tag`) from any thread. The timer state is guarded by an instance lock, and the tick always runs on the dispatcher thread. Calls from other threads no longer throw `InvalidOperationException`.
- Every constructor rejects `DispatcherPriority.Inactive` with `ArgumentException` (parameter `priority`) and an undefined priority with `InvalidEnumArgumentException`. The constructor that takes an interval and a callback starts the timer; it checks the callback, the dispatcher, the interval range and then the priority, in that order.
- `Start` queues one operation at inactive priority and records the due time. When the interval has elapsed the dispatcher promotes the operation to the timer priority (`Promote`). Stopping removes the queued operation from the dispatcher queue, so repeated start and stop does not accumulate entries.
- After the `Tick` handlers return, the timer is armed again (`FireTick`, then `Restart`), so the next interval is measured from the end of the handler. A handler that runs longer than the interval is not followed by an immediate tick. As in WPF, an exception that leaves the `Tick` handler is offered to `Dispatcher.UnhandledException` and does not arm the timer again.
- Changing `Interval` while the timer runs moves the due time of a tick that is still waiting. A tick that has already been promoted stays queued and is delivered.
- Starting a timer on a dispatcher whose shutdown has finished does not throw; its tick is never delivered.
- RPF differs from WPF in one detail: a zero interval is promoted on the next processing pass, not immediately in `Start`, so that a handler that stops and starts its own zero-interval timer cannot loop inside `Dispatcher.Pump`.

## DispatcherSynchronizationContext

- `Post` queues the callback at the priority of the context and routes its failures to `Dispatcher.UnhandledException`.
- `Send` runs the callback at once at send priority when it is called on the dispatcher thread and `BaseCompatibilityPreferences.InlineDispatcherSynchronizationContextSend` is true (the default). Otherwise, and from any other thread, it invokes through the queue at the priority of the context and waits.
- A `Send` from another thread uses the legacy `Dispatcher.Invoke(DispatcherPriority, Delegate, object)` as WPF does, so a failure of the callback is offered to `Dispatcher.UnhandledException` on the dispatcher thread and is not thrown to the caller; when no handler handles it, it leaves the dispatcher loop. A send whose operation is aborted, for example by dispatcher shutdown, returns to the caller without an exception. The caller is released in every case.
- `CreateCopy` returns the same instance when `ReuseDispatcherSynchronizationContextInstance` is true. Otherwise it returns a new context that keeps the priority, or that has normal priority when `FlowDispatcherSynchronizationContextPriority` is false.
- While an operation runs, and while an owner-thread `Send`-priority `Invoke` runs inline, `SynchronizationContext.Current` is the context that the same two switches select: the dispatcher's one shared context, a new context with the priority of the operation, or a new context with normal priority. The previous context is restored afterwards.
- `Wait` calls `WaitForMultipleObjectsEx` directly on Windows while `Dispatcher.DisableProcessing` is active, so that nothing is pumped during the wait. Other platforms never pump messages in a wait, so they use the runtime wait.
- The three switches seal on their first read (a read by the dispatcher, a context or `CreateCopy`); a later change throws `InvalidOperationException`. The defaults are false, true and true, as in WPF on .NET.

## HandleDispatcherRequestProcessingFailure

`BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure` is read each time the dispatcher records a failed request (`Dispatcher.OnRequestProcessingFailure`). The failure is logged (the log keeps the first and last hundred entries), then `Continue` returns, `Throw` raises `InvalidOperationException` with the WPF message, and `Reset` clears the outstanding wake request so that the next one is made again. RPF has no native message post or timer that can fail. The only request that can fail is the signal that wakes a waiting frame, so this reader is reached only if that signal throws `SynchronizationLockException`, which does not happen in practice. The behaviour is covered by direct tests of the handler.

## Other compatibility switches

| Switch | Reader in RPF |
| --- | --- |
| `BaseCompatibilityPreferences.ReuseDispatcherSynchronizationContextInstance`, `FlowDispatcherSynchronizationContextPriority`, `InlineDispatcherSynchronizationContextSend` | `DispatcherSynchronizationContext.Send` and `CreateCopy`, the context installed around each dispatcher operation and each owner-thread send-priority invoke |
| `BaseCompatibilityPreferences.HandleDispatcherRequestProcessingFailure` | `Dispatcher.OnRequestProcessingFailure` |
| `FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported` | `SystemColors.InactiveSelectionHighlightBrushKey` and `InactiveSelectionHighlightTextBrushKey`, which become `ControlBrushKey` and `ControlTextBrushKey` when the switch is false; the first read seals the switches |
| `FrameworkCompatibilityPreferences.ShouldThrowOnCopyOrCutFailure` | `RichTextBox` copy and cut: an `ExternalException` from the clipboard is swallowed unless the switch is true, and a failed cut keeps the text. The text box copy and cut commands belong to the text box work and are not changed here |
| `CoreCompatibilityPreferences.IsAltKeyRequiredInAccessKeyDefaultScope` | `AccessKeyManager` (already read) |
| `CoreCompatibilityPreferences.EnableMultiMonitorDisplayClipping` | Not applicable. WPF reads it when it creates the render target of a window on Windows to disable clipping to the visible monitor region. RPF windows are not backed by that render target and have no such clip step, so the value is stored and sealed but nothing reads it |
| `FrameworkCompatibilityPreferences.KeepTextBoxDisplaySynchronizedWithTextProperty` | `TextBox`, after each edit publishes the `Text` property (see [textbox-text-properties.md](textbox-text-properties.md)); the first edit seals the switches |

`FrameworkCompatibilityPreferences.AreInactiveSelectionHighlightBrushKeysSupported`, `KeepTextBoxDisplaySynchronizedWithTextProperty` and `ShouldThrowOnCopyOrCutFailure` seal like the WPF properties. A program that changes them after any reader has run gets `InvalidOperationException`, as in WPF.

## Performance

No benchmark has been run for this change; the owner deferred measurement. Entry points for a later pass: `DispatcherTimer.Start`, `Stop` and one tick delivery (`Dispatcher.Pump` after the interval), `DispatcherSynchronizationContext.Post` and `Send` on the owner thread. Compatibility switches are read as static field reads (after the one-time seal), with no lookup on the hot paths. Each queued operation creates one `DispatcherSynchronizationContext` as upstream does.

Verified on Linux. Not verified on Windows or macOS.
