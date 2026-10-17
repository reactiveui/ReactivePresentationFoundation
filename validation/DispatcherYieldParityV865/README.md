# Dispatcher Yield parity V865

Scope: the two ordinary public structs, their four declared public method rows
(including the IsCompleted getter), the property row, and two Dispatcher.Yield overloads. Metadata
also compares the property row, struct flags, interfaces, constructors and custom
attributes against Microsoft.WindowsDesktop.App.Ref **10.0.13**. Consequently the
metadata receipt contains nine rows: two types, six methods, one property.

Build the actor into `artifacts/dispatcher-yield-v865/actor`, then run the focused
TUnit project with coverage. All three new product files must be included in the
changed-code coverage manifest; the required minimum is 98% lines and branches.
The composed root validation passes four focused tests; retained receipts and
coverage are linked below.

`Genuine` compiles the unchanged shared caller against the pinned genuine WPF
reference. `BinaryCaller` accepts an isolated runtime directory (containing the
facade and implementation and dependencies) and that genuine caller DLL. It
verifies forwarded return type identity, real await suspension and continuation
execution, the standard INotifyCompletion path, and unchanged caller bytes.
Negative host controls: repeat with the facade absent, then with implementation
absent. Both must fail; these controls prohibit host assembly fallback.

`Metadata` compares full selected signatures without executing reference bodies.
Its receipt does not establish Windows native message-loop runtime behavior.
Retained original MIT-licensed official source inputs are under `OfficialSource`.

The continuation post helper uses the composed dispatcher operation admission
path. It uses the genuine `callback` null argument
name and discards rejected operations without throwing after shutdown.
The composed lifecycle slice admits work until shutdown-finished; event-hook
registrations are published before terminal closure. Late yield continuations
are discarded, and queued continuations are aborted during final draining.

See [composed validation](../../docs/validation/dispatcher-yield-shutdown-2026-10-17/README.md)
for four passing tests, 100% selected line/branch coverage, unchanged genuine
caller execution and all nine semantically exact metadata rows. The original
raw-render metadata failure and complete v943 comparator receipts are retained.

The latest v943 comparator records method implementation flags, calling
conventions, defaults, modifiers and property accessor metadata. Retained
mutation controls verify that declaration differences are rejected while
equivalent nullable context/value encodings are accepted.
