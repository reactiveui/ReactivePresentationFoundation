# Application Exit lifecycle parity validation

This bounded fixture covers the real `System.Windows.Application.Exit` event, protected virtual `OnExit(ExitEventArgs)`, and their integration into the existing application shutdown path. It uses the standalone exit arguments and delegate contracts retained by ExitEventArgsParityV1571.

The canonical event add/remove and protected raise verify dispatcher ownership. `OnExit` captures the subscriber delegate and delivers the application sender and original arguments, including null supplied by a derived caller. Overrides can call base or suppress notification. Calling the protected raiser alone does not initiate shutdown. Application now uses file-wide `#nullable disable annotations` and removes reference-type `?` annotations to match the selected members’ raw nullable encodings. This corrects the initial enclosing nullable-context mismatch; annotation-only edits outside the Exit integration do not change runtime behavior and do not establish whole-Application metadata parity.

Accepted shutdown commits the shutdown flag before closing windows, attempts every close, raises Exit once after all window-close attempts with the committed exit code, retains the handler's final code in a finally block even when it throws, then shuts down the global browser registry. The earliest failure wins across window closing, Exit notification, and browser cleanup. Repeated or callback-reentrant shutdown does not raise again or overwrite the committed code. Existing Run/session cleanup and singleton/MainWindow retention are preserved.

Consumer-facing behavior and an application example are documented in [Application Exit lifecycle](../../docs/application-exit-lifecycle.md).

## Retained guidance

[Application.cs](Guidance/Application.cs.txt) is the complete dotnet/wpf v10.0.0 canonical source, copied byte-for-byte from StartupEventArgsParityV1570's retained source. Origin: `https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Application.cs`. [LICENSE.TXT](Guidance/LICENSE.TXT) retains the repository MIT license and [SHA256SUMS](Guidance/SHA256SUMS) records SHA-256 hashes. Canonical Exit accessors and OnExit are adapted using a private typed delegate field instead of WPF's general event store.

## Fixture structure

GenuineCaller compiles its Application-derived callers against official `Microsoft.WindowsDesktop.App.Ref` 10.0.13 `ref/net10.0`, supplied as `OfficialReferenceDirectory`. CallerHost executes this caller against the candidate closure. FocusedTests runs genuine C# subscribers, overrides, owner and foreign threads, real Application/Window/ApplicationSession lifecycle operations, and implementations of the published host/browser backend interfaces. The real production code owns lifecycle transitions, browser registration, dialog composition, and cleanup. No runtime-emitted type or substitute lifecycle implementation is used. Serial owner isolation restores the singleton field only between independent scenarios.

CallerHost and FocusedTests explicitly reference eight physical assemblies in `CandidateDir`: PresentationFramework, PresentationCore, WindowsBase, RPF.WindowsBase, RPF.Core, System.Xaml, ReactiveUI.Primitives, and AngleSharp. ClosureGuard rejects missing assemblies and fallback loads and prints their hashes. Root staged six paired 1111 producer modules with matching PDB/source documentation plus the physical ReactiveUI.Primitives and AngleSharp dependency DLLs before execution. .NET 10.0.13 is pinned with roll-forward disabled.

The focused suite covers identity, multicast order, subscriber removal, null protected raises, subscriber exceptions, override base/suppression, owner affinity, empty shutdown, repeated/reentrant shutdown, Run and session exit codes, window-close ordering and live dispatcher state during Exit, retained singleton/main window, multiple window failures, Exit versus browser failure precedence, cleanup after failure, and rejected presenting-dialog shutdown without notification or code commitment.

Metadata projects the complete raw Exit event and add/remove/OnExit methods from the shared FullMetadata extractor, including flags, calling convention, parameter names and types, return metadata, virtual slots, compiler/nullable attributes, and nullability. It also reports enclosing type attributes separately for interpretation. Compare official and candidate member projections and run all leaf mutations; do not claim whole-Application parity from this bounded projection.

`changed-lines.json` selects complete event accessor bodies, the entire changed Shutdown(int) body, and the complete OnExit body (including unchanged close-attempt and failure-precedence paths). Require at least 98% line and branch coverage over that complete selection, not merely inserted lines.

## Status and limits

Root verification accepted the bounded Exit integration using the final actor1627 closure:

- The third strict framework build passed with 0 warnings and 0 errors in 51.63 seconds (`/tmp/recovery-v1602-results/framework-third.log`).
- The final focused second launcher passed all 12 tests with 0 failures and 0 skips on actual .NET 10.0.13 (`/tmp/recovery-v1627-results/focused-second-launcher`).
- The official-reference-compiled caller passed against the physical candidate closure (`/tmp/recovery-v1627-results/caller-launcher`).
- Raw and semantic selected-member metadata matched for `Exit`, `add_Exit`, `remove_Exit`, and `OnExit`, including nullable encodings; all 145 leaf mutation controls were rejected (`/tmp/recovery-v1627-results/Application-exit-comparison.json`). The comparator’s generic scope label does not expand this bounded member projection to all Application APIs.
- Complete selected accessor, `Shutdown(int)`, and `OnExit` bodies passed the 98% threshold with 32/32 executable lines and 10/10 branches covered (100%; `/tmp/recovery-v1627-results/whole-method-coverage-second.json`). Unchanged close-attempt and failure-precedence paths are included. Annotation-only exclusions and unchanged helpers are recorded in the fresh1624 source-scope journal.

The earlier raw nullable-context mismatch was corrected through the file-wide annotation alignment described above. The first focused execution passed 11/12 tests and failed because the fixture lacked the ReactiveUI.Primitives.Core dependency; adding its PackageReference corrected the fixture, and the second execution passed 12/12. Those earlier attempts remain history and are not substituted for final acceptance evidence.

Root owns compilation, producer copy, and execution. The [acceptance record](../../docs/validation/application-exit-2026-10-17/README.md) links the independently extracted and verified [evidence archive](../../docs/validation/application-exit-2026-10-17/evidence.tar.gz) and [SHA-256 manifest](../../docs/validation/application-exit-2026-10-17/SHA256SUMS), including initial failures, final receipts, frozen sources and binary provenance. This is candidate runtime evidence against an official-reference-compiled caller, not Windows-runtime replay or whole-Application API parity.

This work does not add Startup/session-ending events, native operating-system shutdown integration, or change Application singleton/MainWindow retention. The host and browser helpers exercise supported integration seams without claiming native window or browser-engine behavior.
