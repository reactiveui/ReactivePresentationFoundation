# SessionEndingCancelEventArgs parity validation

This bounded fixture covers `System.Windows.SessionEndingCancelEventArgs` and `SessionEndingCancelEventHandler` in PresentationFramework. The args inherit `CancelEventArgs`, have one internal `(ReasonSessionEnding reasonSessionEnding)` constructor, preserve any underlying byte without validation, and expose an explicit read-only `ReasonSessionEnding` getter. Cancellation is inherited and initially false. The existing production `ReasonSessionEnding` enum is reused. Nullable annotations remain oblivious. The getter has no setter or CompilerGenerated annotation.

The [session ending cancellation contract](../../docs/session-ending-cancel-event-args.md) describes the standalone surface. `ReasonSessionEnding` uses byte storage with `Logoff = 0` and `Shutdown = 1`; undefined values are retained unchanged. Ordinary consumers cannot directly invoke the internal constructor. Writes to inherited `Cancel`, including resets to false through a `CancelEventArgs` reference, leave the reason unchanged and affect only that instance. Multicast subscribers share that cancellation state and can overwrite it.

Complete unmodified canonical dotnet/wpf v10.0.0 args and Application sources and the MIT license are retained in [Guidance](Guidance/SOURCES.md), with upstream URLs and SHA-256 hashes. Application.cs provides the delegate declaration and is retained only as guidance; production Application.cs is untouched.

`GenuineCaller` must compile against genuine Microsoft.WindowsDesktop.App.Ref **10.0.13** `ref/net10.0`, passed as `OfficialReferenceDirectory`. `CallerHost` then executes that unchanged caller against six explicitly referenced physical candidate assemblies. `ClosureGuard` rejects missing assemblies and fallback paths and prints their hashes. The internal constructor is invoked through reflection, since consumers cannot directly construct these args.

`Metadata` links the shared V1340 `FullMetadata` extractor/comparator. Extract and compare both named types separately against the official reference, preserving raw nullable encodings, declared public/protected methods, accessors, attributes, and CompilerGenerated markers. Run the comparator's leaf mutation controls. Internal constructor and private-setter absence are also checked by the genuine caller.

Six focused TUnit cases cover physical closure, constructor/base/getter/delegate shape, all 256 reason values, inherited cancellation defaults and repeated/reset writes through a base view, per-instance independence, unchanged reason after cancellation, multicast identity/order/removal, null delegate inputs, and unchanged subscriber exceptions that preserve prior cancellation and skip later handlers.

`changed-lines.json` selects both complete production sources. Require at least **98% line and branch coverage** over the whole selected executable source, with zero-denominator branches reported N/A. The declaration-only delegate has no executable denominator. The fixture pins .NET 10.0.13 with roll-forward disabled.

Root verification accepted the frozen V1589 actor closure of six modules with their PDBs retained by the root review. The strict framework build in `/tmp/recovery-v1589-results/framework-third.log` completed with **0 warnings and 0 errors**. The evidence below is retained in the [accepted root dossier](../../docs/validation/application-event-args-2026-10-17/README.md), whose archive and checksum manifest passed independent verification.

| Evidence under `/tmp/recovery-v1589-results/` | Accepted result |
| --- | --- |
| `SessionEndingCancelEventArgs-comparison.json` | Raw and semantic equality; all 46 leaf mutations rejected |
| `SessionEndingCancelEventHandler-comparison.json` | Raw and semantic equality; all 159 leaf mutations rejected |
| `SessionEndingCancelEventArgsParityV1572-focused-second-launcher/` | 6 passed, 0 failed, 0 skipped; launcher exit 0, no timeout |
| `SessionEndingCancelEventArgsParityV1572-whole-source-coverage-second.json` | 4/4 executable lines covered (100%); 0/0 branches, N/A; threshold passed |
| `SessionEndingCancelEventArgsParityV1572-caller-launcher/` | Genuine Microsoft.WindowsDesktop.App.Ref 10.0.13 caller passed against the six physical candidate modules on .NET 10.0.13; launcher exit 0, no timeout |

The declaration-only handler adds no executable coverage denominator. Coverage applies to the complete selected sources, not the runner's aggregate closure percentage. The initial focused launcher reported six passing tests, but coverage export exhausted disk space and exited 134; that attempt is **incomplete and not accepted**. Before the successful second run, root restored all `.orig` originals and compared all six DLL/PDB pairs against the frozen actor closure. This standalone contract does not implement an `Application.SessionEnding` event or `OnSessionEnding` hook, OS session lifecycle handling, native messages, application shutdown, or Windows runtime replay.
