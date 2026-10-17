# ExitEventArgs parity validation

This bounded fixture covers `System.Windows.ExitEventArgs` and `System.Windows.ExitEventHandler` in PresentationFramework. The args derive from EventArgs, have only an internal `(int exitCode)` constructor, retain the canonical mutable internal `_exitCode` field, and expose an explicit public read/write `ApplicationExitCode` property. Every signed 32-bit value passes through without validation or normalization. Reference nullable annotations remain oblivious; explicit accessors avoid automatic-property compiler attributes.

The consumer-facing [exit event arguments contract](../../docs/exit-event-args.md) describes construction, mutable code storage, and direct delegate dispatch. Root verification accepted this standalone payload on the frozen v1589 six-assembly candidate closure. The [accepted root dossier](../../docs/validation/application-event-args-2026-10-17/README.md) retains the evidence in an independently verified archive with a checksum manifest.

Complete canonical dotnet/wpf v10.0.0 sources and license are retained in Guidance:

- [ExitEventArgs.cs](Guidance/ExitEventArgs.cs.txt), from [the canonical source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/ExitEventArgs.cs).
- [Application.cs](Guidance/Application.cs.txt), containing the canonical delegate declaration, from [the canonical source](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Application.cs).
- [MIT license](Guidance/LICENSE.TXT), from [the canonical license](https://github.com/dotnet/wpf/blob/v10.0.0/LICENSE.TXT).
- [Source hashes](Guidance/sources.sha256).
- [Official reference declarations](Guidance/reference-declarations.jsonl), selected without assembly execution from the existing official Microsoft.WindowsDesktop.App.Ref 10.0.13 declaration inventory at `docs/validation/api-parity-baseline-2026-10-16-2121/compact-raw/reference-declarations.jsonl.gz`. The args have exactly three public declared rows: public getter, public setter, and property. The delegate has the standard four declared rows including its constructor, Invoke, BeginInvoke, and EndInvoke.

GenuineCaller must compile against Microsoft.WindowsDesktop.App.Ref 10.0.13 `ref/net10.0`, supplied as `OfficialReferenceDirectory`. CallerHost and FocusedTests explicitly reference all six physical candidate assemblies. ClosureGuard rejects missing physical files and fallback resolution and prints each loaded file's SHA-256. The caller reflects the internal constructor because ordinary consumers cannot construct these args.

Metadata links the shared `GenericRoutedPropertyOwnershipParityV1340/Metadata/FullMetadata.cs` extractor/comparator. Extract and compare both named types separately against the official reference, including raw attributes, nullable encodings, accessor metadata, and compiler attributes; run its leaf mutation controls. .NET 10.0.13 is pinned with roll-forward disabled.

Six focused TUnit tests cover physical closure, constructor/property/field/delegate shape, initial signed code extremes, repeated mutations and resets, independent instances and reference equality, sender/args identity, multicast mutation order and removal, null delegate inputs, and unchanged exception propagation with skipped later subscribers. `changed-lines.json` selects the whole executable args file. Require at least 98% selected-file line and branch coverage; the declaration-only delegate has no executable denominator, and a zero branch denominator is N/A. The accepted results below apply to the complete new args implementation file, not a selected subset of its executable lines.

## Accepted root results

The independently read records in `/tmp/recovery-v1589-results` establish:

- `framework-third.log`: strict framework build succeeded with zero warnings and zero errors.
- `pdb-review.log`: identity and every source document verified for all six frozen candidate modules, totaling 1,109 documents.
- `ExitEventArgs-comparison.json` and `ExitEventHandler-comparison.json`: raw and semantic metadata equality passed against the official reference; respectively 102 and 159 leaf mutations were rejected.
- `ExitEventArgsParityV1571-focused-launcher/receipt.json` and `stdout.log`: exit 0, no timeout, six focused tests passed, zero failed, zero skipped.
- `ExitEventArgsParityV1571-whole-source-coverage.json`: complete new `ExitEventArgs.cs` implementation selected; 5/5 executable lines covered (100%), 0/0 branches (N/A), 98% gate passed. The declaration-only delegate has no executable denominator.
- `ExitEventArgsParityV1571-caller-launcher/receipt.json` and `stdout.log`: genuine-reference caller passed against the physical candidate closure on actual .NET 10.0.13, exit 0 without timeout.

Root acceptance and independent archive verification are complete; the linked dossier retains the evidence and checksum manifest. Application exit lifecycle verification is separate and is not certified by these payload results.

This contract supplies a standalone event-data payload and a delegate only. It does not implement or certify `Application.Exit` notification, `OnExit` integration, shutdown orchestration, propagation to process exit status, or an Application lifecycle, and does not modify Application.cs. Retaining canonical Application.cs as delegate guidance does not extend that scope. Official-reference comparisons and candidate execution do not constitute a Windows WPF runtime oracle.
