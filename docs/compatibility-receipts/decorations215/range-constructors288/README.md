# Inline range constructor receipt

Windows x64 and scoped Fedora45 linux-x64 NativeAOT, 2026-10-24. This is a tested increment of the still-partial document parity task. It adds `Span`, `Bold`, `Italic`, `Underline`, and `Hyperlink(TextPointer start, TextPointer end)` with native parameter names, validation order and effective oblivious nullability. Hyperlink now has the native nonmergeable editing attribute. Exact equality of every public type attribute is not claimed.

## Implemented behavior

Range construction normalizes endpoints, validates document/paragraph identity and nonmergeable ancestry, lifts boundaries to their common owner, and wraps existing identities. Attribute inheritance and explicit mergeability overrides are honored. Whole-content and interior boundaries differ as native WPF requires, including semantic spans, custom Runs, adjacent Runs and reversed pointer gravity.

Editing splits preserve the runtime type through its public parameterless constructor. Missing and throwing constructors retain native exception types and completed prior mutations. Writable local dependency properties copy their resolved values: bindings become values, mutable brushes and arbitrary object references retain identity, read-only properties retain the new constructor's state. The legacy CLR TargetName property is copied explicitly; its wider dependency-property API gap remains open.

Before a new Run's Text callback, its trailing text is physically nested inside the source Run. Pointers, symbol offsets and text ranges observe that structure while the source Text property still has its cached old value. Initial text publication is journaled once. Successful splitting lifts the child into a sibling before the source Text callback. A throwing initialization callback retains the nested state; subsequent child edits change physical ranges while the parent Text property remains cached, matching the native probes. Document and TextBlock text/layout traverse physical prefix and child content.

Wrapping commits its physical range before sequential logical-parent publication. The earlier native Bold tests establish the observable parent frontier and first-failure behavior for those cases. This does **not** establish all inherited metadata callback phases; the separate font counterexample below remains unmatched.

## Current managed evidence

Strict Debug Presentation builds and dependencies for net10.0 and net11.0 have zero warnings/errors. Per TFM, six disjoint groups pass: core 1971, documents 382, isolated style 19, earlier focused cases 309, RunSplit anchors 6, and range constructors 256. That is 2943 per TFM, 5886 executions. Seven relevant Skia text rendering classes add 41 per TFM: **5968 executions total, zero failures/skips**. The Skia consumer loads the same final PresentationFramework DLL as the product build.

[test-summary.json](test-summary.json) contains exact filters and counts. [nonmergeable-validation-summary.json](nonmergeable-validation-summary.json) records final build, differential, warning and coverage scope. [final-identities.tsv](final-identities.tsv) verifies current product/test/probe sources and Windows DLLs; the additional identity tables retain raw probe and Linux identities.

The 256 range cases include the initial 107 and 149 boundary, runtime construction, property-copy, transient-state and projection cases. Native-calibrated red runs are retained. The 49-case initial boundary red run had 34 genuine behavior failures plus one fixture typo, which was corrected before final green validation. Custom runtime-type and transient-state groups each failed all three cases against their frozen previous products. The original 107-case identical-DLL red/green evidence remains historical, including pre-API 107 failures, pre-formatting-publication 17 failures and pre-sequential-publication four failures. Its old counts and identities are archived under `pre-review/`; they are not the current final binary identities.

TUnit assertions are awaited. Scoped whitespace checks and `git diff --check` pass. The Mtpunittest MCP server inspected one fresh 256-case net10 Cobertura file. It exposes coverage inspection, so test execution used Microsoft.Testing.Platform directly. That focused report is not a union or patch-coverage gate. Reactive Memory tools were absent from the enabled inventory; unavailable calls were not fabricated.

## Native and NativeAOT evidence

Fresh Windows native WPF/RPF outputs match for the 150-line boundary/runtime-type oracle, nine detailed Run Text callback/pointer lines, eight callback-failure lines, six local-value-copy lines and nine constructor behavior lines. Three constructor type-metadata lines deliberately differ and remain visible in the raw outputs. The native reference is Microsoft WindowsDesktop 10.0.13; probes compile outside repository imports.

Seven final Linux NativeAOT programs publish and exit zero. Their 65/46/18/150/9/8/6 trace lines match the Windows WPF oracle after line-ending normalization. These cover the original range/callback/atomic probes plus the new boundary, nested Run, failure and local-value probes. `linux-nonmergeable-verify.sh` is the current operational overlay harness; the older `linux-verify.sh` records the initial narrower stage. The existing `/root/rpf-cleanup-validation` snapshot receives the changed Documents/TextBlock files, then builds Release/net10 PresentationFramework with existing reference outputs. This is a scoped overlay, not a complete rebuild of every current framework source on Linux.

Detailed native publishes retain 66 individual trimming warnings outside the changed Documents/TextBlock files. None was suppressed; no warning-free or complete framework NativeAOT support is claimed. Span and Run carry `PublicParameterlessConstructor` trimming annotations to preserve custom editing shells; native WPF lacks these annotations. Hyperlink's oblivious constructor also needs a compiler nullable context because its existing RPF type context differs. Effective constructor nullability matches; raw compiler/trimming attribute equality remains open.

The local-value NativeAOT fixture explicitly roots its application Source public properties. Its unrooted source, failing countertrace and identities are retained: without that root, the reflective binding resolves to -1 because the getter is trimmed. The rooted case verifies editing value-copy behavior; it does not fix general reflective binding NativeAOT support.

## Mandatory next increment and wider gaps

[native-run-split-inheritance.txt](native-run-split-inheritance.txt) contains 16 native font/text callbacks, whereas the current RPF path emits four Text callbacks. Native inherited FontSize observers see additional detach/reinsert transitions. Implement these next with native differential TUnit tests, physical ownership independent of logical Parent, and stop-on-first-failure semantics. Do not treat the current text-only matches as all-metadata callback parity. [nonmergeable-remaining-actions.json](nonmergeable-remaining-actions.json) retains this counterevidence and the remaining actions.

Deeper reentrant editing, formatting/serialization of retained nested Runs, ordinary detached TextPointer containers, general collection reparenting and exact collection API shape, Span serialization, Hyperlink's wider API, RichTextBox/FlowDocument line-height and complete WPF/native AOT parity remain incomplete.

## Reproduce and retain evidence

Build `tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj` with `dotnet build -c Debug -f <net10.0|net11.0> -p:RPFPlatformTargetFrameworks=<same> -m:1 -nr:false`. Execute its fresh DLL with `--treenode-filter <filter> --progress off --no-ansi`, using the exact filters in the summary. Skia groups use their separate project/DLL recorded there.

For native probes, copy only the selected C# oracle into a scratch directory outside this repository with its selected project. Use the WPF project or the raw-DLL RPF project with an absolute FrameworkDllDirectory. Do not compile all loose oracle sources together: several define the same entry point.

`evidence.zip` losslessly contains 326 evidence members: 109327795 original bytes compressed to 10558156 bytes. Every member was read back and SHA256 verified. [evidence-manifest.tsv](evidence-manifest.tsv) records lengths/hashes, and [evidence.sha256](evidence.sha256) records the archive hash. `pre-review/` preserves the original README/counts/identities/trace summary; `post-review/` contains the added build/test/format/coverage/native logs. Old loose rpf-* and linux-native-* traces are historical pre-review observations. Final outputs use final-* names. Frozen binaries stay in ignored working artifacts rather than this receipt.

Published receipt text uses LF with one final newline. Original tested input bytes changed by this normalization remain under `frozen-receipt-inputs/` in the archive. The canonical final identity table hashes the normalized loose probe sources; per-agent raw identity tables continue to describe the inputs actually executed. Product source identities were unchanged.
