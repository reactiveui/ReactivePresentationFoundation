# Binding compiler follow-up evidence — 2026-10-18

Retained actual portable compiler results: **52/52 focused cases passed, no skips** (50 attached-assignment cases plus two nested converter cases). These are separate runs, not a full SDK suite. Product scope is exactly `BindingElementEmitter.cs` and `BindingMarkupParser.cs`; the pending DefaultValueConverter follow-up is excluded. No additional platform parity, full post-merge graph build or pre-fix failure reproduction is claimed.

| Check | Actual result | Retained evidence |
| --- | --- | --- |
| Attached assignment, v3244 | 50 passed, 0 failed, 0 skipped | [stdout](attached/stdout.log), [receipt](attached/receipt.json) |
| Attached whole two helper methods | 17/17 executable lines, 28/28 branches, 100% each; >=98% gate PASS | [gate](attached/result-final.json), [scope](attached/scope.json), [raw Cobertura gzip](attached/coverage.cobertura.xml.gz) |
| Nested converter, v3294 | 2 passed, 0 failed, 0 skipped; generated consumer C# compiled and executed | [stdout](converter/stdout.log), [receipt](converter/receipt.json) |
| Converter changed line 472 only | 1/1 executable line (100%); 0 branches, N/A; gate PASS | [gate](converter/result.json), [scope](converter/scope.json), [raw Cobertura gzip](converter/coverage.cobertura.xml.gz) |
| SDK graph build, v3242 | exit 0; 0 warnings, 0 errors | [stdout](sdk-graph/stdout.log), [receipt](sdk-graph/receipt.json) |

The attached gate selects `BindingElementEmitter.cs` ranges 146–157 and 232–253, covering both complete helper methods. The converter gate selects only `BindingMarkupParser.cs` line 472, the executable cast-grouping correction. It does not establish >=98% coverage for the existing surrounding converter method. The test runner's module-wide percentages in raw stdout describe a broader denominator and are not the scoped gates above. Both runs used the retained [coverage settings](coverage-settings.xml); the gate JSON retains original raw-report SHA-256 hashes and source hashes.

## Behavior exercised

The [attached fixture](fixtures/BindingAttachedAssignmentCompilerTests.cs) contains ten test methods expanding to 50 cases. It rejects duplicate attribute/property-element assignments for all 25 already supported attached targets, preserves `RPF1001` source path/line/column, checks sibling duplicates and framework ToolTip/exact-ScrollViewer aliases, distinguishes unrelated dependency properties with the same suffix, and preserves [application-owned ToolTip](fixtures/BindingToolTipOwner.cs) independence. The 50th case checks rejection of a detached Binding property element before emitting an assignment. This change adds no attached target support.

The [converter fixture](fixtures/FrameworkInitializationCompilerTests.BindingConverter.cs) expands one test method into two cases. Each compiles actual emitted initialization C# through the installed SDK Roslyn compiler and executes an isolated portable consumer against actual portable product assemblies using the retained [compiler/execution helper](fixtures/FrameworkInitializationCompilerTests.cs) and [runtime host helper](fixtures/GeneratedFixtureRuntime.cs). The root-only resource case falls back from Grid to UserControl; the other adds a same-key Grid converter and selects that nearest resource. Each asserts converter reference identity, initial `Collapsed` visibility, then `Visible` after changing `IsEnabled`. The product correction changes `(IValueConverter)condition ? local : outer` to `(IValueConverter)(condition ? local : outer)` in generated lookup code.

## Setup failure and build timing

The earlier v3289 converter run had two failed cases because SDK discovery raised `DirectoryNotFoundException` for `/tmp/recovery-v1201-runtime13/sdk` before consumer compilation. Retain its [stdout](converter-setup-failure/stdout.log), [stderr](converter-setup-failure/stderr.log) and [receipt](converter-setup-failure/receipt.json). Resolving the SDK link under the runtime's resolved installation root enabled the subsequent actual v3294 run above. This was an environment setup failure, not evidence of a product bug or an old-product failing baseline.

The v3242 SDK project graph build succeeded before later external changes. The two compiler product files were unchanged between that build and these focused checks; this receipt does not establish a full post-merge graph build after those external changes. Historical validation totals and four-host native/portable screenshots remain separately scoped in the [original parity packet](../binding-validation-parity-2026-10-18/README.md).

## Retained inputs and limits

[Product-source snapshots](product-source/) contain exactly the two compiler files. [Fixtures](fixtures/) retain the current relevant tests, compiler execution support and SDK test project, including markup strings used to generate ephemeral consumers. The helper deletes each generated temporary consumer after execution; no separate generated consumer binary or output transcript was retained. Fixtures are source snapshots for audit within the repository, not a standalone build distribution. Full repository [MIT notices](LICENSE), including upstream notices, accompany these copies. No new upstream WPF source is copied into this packet.

Raw receipts preserve original absolute paths and tool arguments for provenance; packet links provide the portable retained copies. The focused counts here must not be combined with older parity-suite totals or a pending DefaultValueConverter test proposal.
