# Session ending cancellation contracts

`System.Windows.SessionEndingCancelEventArgs` is a public, unsealed class derived from `System.ComponentModel.CancelEventArgs` in `PresentationFramework`, which also owns `SessionEndingCancelEventHandler`. These types provide standalone cancellation data and a typed delegate for a session ending notification.

## Session ending reason

The existing `ReasonSessionEnding` enum has byte storage: `Logoff = 0` describes the user logging off, and `Shutdown = 1` describes Windows shutting down. The event arguments expose a public getter-only `ReasonSessionEnding` property that returns the supplied reason unchanged.

The constructor does not validate or normalize the enum. Unknown values, including `(ReasonSessionEnding)255`, are retained just like the named values. All 256 underlying byte values are representable. Reading the reason has no side effects, and changing cancellation does not change it. The getter is explicit and has no setter, including a private setter, or compiler-generated getter annotation.

## Event argument construction and cancellation

`SessionEndingCancelEventArgs` has one internal constructor, `SessionEndingCancelEventArgs(ReasonSessionEnding reasonSessionEnding)`, and no public constructor. Ordinary consumers cannot directly construct instances; the parity caller uses reflection to exercise this constructor.

`Cancel` is inherited from `CancelEventArgs` and starts as false. It remains writable through either the derived instance or a `CancelEventArgs` reference. Repeated writes are allowed, and setting it back to false clears an earlier cancellation request. Each instance holds its own cancellation state. Construction only stores the reason; it does not raise an event or initiate shutdown.

## Typed handler dispatch

The delegate signature is `void SessionEndingCancelEventHandler(object sender, SessionEndingCancelEventArgs e)`. Its reference parameters retain canonical oblivious nullable metadata. Direct delegate invocation passes the sender and argument references unchanged, including null references; the delegate declaration adds no null validation.

Multicast subscribers run in invocation-list order and share the same argument object. Later subscribers observe earlier changes to `Cancel` and can reset it to false. Setting `Cancel` does not stop multicast invocation. Standard delegate combination and removal apply. A subscriber exception propagates unchanged and stops later subscribers; any cancellation change made before the exception remains on the argument object.

## Validation scope

The [SessionEndingCancelEventArgs parity fixture](../validation/SessionEndingCancelEventArgsParityV1572/README.md) retains canonical WPF guidance, metadata comparison infrastructure, focused checks, and a caller intended to compile against genuine WindowsDesktop reference assemblies and execute against a physical candidate closure. Root verification accepted the frozen V1589 candidate closure: the strict framework build completed with zero warnings and errors, both named types matched the official reference metadata byte-for-byte, and all six focused checks passed with zero skips. The accepted second coverage run covered all four executable source lines (100%); branches are N/A because the selected sources contain no executable branches. The unchanged genuine-reference caller passed on .NET 10.0.13 against all six physical candidate assemblies. The [fixture README](../validation/SessionEndingCancelEventArgsParityV1572/README.md) records the evidence and the incomplete first coverage attempt. The [accepted root dossier](validation/application-event-args-2026-10-17/README.md) retains the independently verified evidence archive and checksum manifest.

This standalone contract does not establish an `Application.SessionEnding` event, an `OnSessionEnding` hook, OS session notification integration, native message handling, application shutdown behavior, or Windows WPF runtime parity. The retained canonical `Application.cs` supplies guidance for the delegate declaration; its application lifecycle implementation is outside this change.
