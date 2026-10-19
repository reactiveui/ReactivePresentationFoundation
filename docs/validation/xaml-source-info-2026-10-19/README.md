# XamlSourceInfo validation — 19 October 2026

Status: **bounded accepted for the selected managed carrier contract at final admission base `9e643786`.**

This record accompanies `System.Windows.Diagnostics.XamlSourceInfo` in physical `PresentationCore.dll`. It records the final contract, exact WPF 10.0.13 authority, root corrections, and receipt-backed build, test, coverage, metadata, mutation, resource, caller, and package results. Full technical closure remains bound to base `63f06619`: matrix, test, and coverage evidence is under `Evidence/root-v3907/`, and clean ordered-metadata, mutation, resource, caller, and package closure is under `Evidence/downstream-v3948/`. The compact admission recheck at current-main base `9e643786` is under `Evidence/current-main-v3952/`.

## Managed contract

| Area | Accepted behavior or shape |
| --- | --- |
| Construction | `XamlSourceInfo(Uri sourceUri, int lineNumber, int linePosition)` stores the three inputs in that order. |
| URI | The exact reference is retained; null is accepted at runtime; no copy, normalization, resolution, dereference, or file access occurs. |
| Coordinates | Both values preserve every signed `Int32` value without range checks. |
| Public surface | Public, concrete, unsealed, nongeneric class; one public constructor; three public getter properties; no public setters. |
| Implementation profile | Three private auto-setters, three mutable compiler-generated backing fields, and debugger display `{line={LineNumber}, offset={LinePosition}, uri={SourceUri}}`. |
| Dependencies | `System.Object`, `System.Uri`, and `System.Int32`; no product resource, satellite, parser, producer, service, schema, generator, or native dependency is added. |

The selected WPF 10.0.13 reference surface contains seven rows: one constructor, three properties, and three public getters. The reference assembly omits private implementation shape and the debugger attribute. The pinned WPF source and runtime contain them. Candidate-to-reference public comparison and candidate-to-runtime implementation comparison are therefore separate gates.

## Authority

| Authority | Exact identity | Use |
| --- | --- | --- |
| WPF source | dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` | Constructor behavior, private auto-property shape, and debugger display |
| Reference assembly | `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`; SHA-256 `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` | Public declarations and genuine-reference compilation |
| Runtime assembly | Same assembly identity; SHA-256 `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` | Selected compiled implementation metadata and symbolic IL |

The complete package, MVID, source, license, final-base, source-file, tool, package, and evidence pins are in [PINS.md](PINS.md).

## Root corrections

Root preserved the public and runtime contract while adapting the prepared packet to repository policy and the final base:

1. During initial integration, root temporarily moved the constructor before the properties to satisfy analyzer ordering. Independent review restored the exact WPF property-then-constructor declaration order and root added conditional SST1201 and SST2241 suppressions to the constructor. The suppressions are absent from normal metadata; this removes the selected method-table-order difference. One analyzer-rejected blank line was also removed.
2. Named constants and an early return removed strict analyzer findings from the main test without changing its seven cases.
3. The source-caller include path was corrected after relocation. Caller headers, namespace, and named constants were adapted to repository analyzers without changing observations.
4. Restore uses the declared project graph so the net8-only source-generator owner is not forced to another target framework.
5. The three retained tools were rewritten into named source files (`CoverageMutatorProgram.cs`, `MetadataInspectorProgram.cs`, and `NegativeControlsProgram.cs`) to satisfy strict analyzers while preserving their command contracts. Their complete-file coverage was measured after the rewrite.
6. Named matrix environment, analyzer, disk-capacity, and restore attempts remain beside the accepted matrix results. The downstream packet separately labels its failed packaging attempts as diagnostics. Provisional root metadata, mutation, resource, package, and package-caller evidence was removed after the clean downstream closure superseded it.

[ROOT-CORRECTIONS.md](Evidence/root-v3907/integration/ROOT-CORRECTIONS.md) preserves the detailed chronology and boundaries.

## Build and behavior results

All final Release builds completed with zero warnings and zero errors:

| Scope | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | --- | --- | --- | --- |
| `RPF.PresentationCore` | Passed | Passed | Passed | Passed |
| Focused fixture | Passed | Passed | Passed | Passed |
| Canonical `RPF.Presentation.Tests` host | Passed | Passed | Passed | Passed |
| Source caller | Passed | Passed | Passed | Passed |

The focused fixture and canonical host each discovered and passed exactly seven selected cases on every target, with zero failed or skipped. The matrix therefore contains 56 successful selected case executions. The four matrix source callers also ran successfully.

The accepted cases cover signed boundary values, the exact URI reference, null URI behavior, independent instances, public declarations, nullable-oblivious metadata, private auto-property shape, compiler markers, and the exact debugger display.

## Current-main admission recheck

Main advanced from the full technical-closure base `63f06619edad5abc203ed51082151bf80dc444f0` through `24a49805e9f5f0bd03f2f229aecb8f4335cbbd1c` to final admission base `9e6437862e2ccd993010d917df9a687dec515d72`. The first commit adds a conditional CA1721 suppression to `Transform3D.Value`; the second adds collection-view/binding work. Neither changes the accepted `XamlSourceInfo` source, test, fixture, tools, or WPF authority.

At exact `9e643786`, strict Release owner and focused-fixture builds pass with zero warnings and errors on all four targets, and each target passes 7/7 focused cases. The complete product file again reaches 8/8 executable lines with 0/0 branches N/A. All four current actors match the exact 65-line emitted-order WPF 10.0.13 runtime metadata and symbolic-IL block. Four source callers, four genuine-reference replays, and four clean package callers exit zero.

The `Transform3D.cs` source change alters complete deterministic owner and package actor bytes without altering the selected `XamlSourceInfo` contract. The current normal package is `RPF.PresentationCore.0.1.0-preview.0.834.nupkg`, SHA-256 `bf95818331566f491c8e0e0ce643ea58dedae49ccaab0cf5db3e6e258d20cb54`: 67 entries, 60 `lib/` assets, four primary DLL/XML pairs, 52 satellites, and no PDB. Each package DLL is byte-identical to its current source actor.

## Coverage and controls

| Complete selected source | Lines | Branches | Result |
| --- | ---: | ---: | --- |
| `src/RPF.PresentationCore/Diagnostics/XamlSourceInfo.cs` | 8/8 (100%) | 0/0 (N/A) | Passed |
| `CoverageMutatorProgram.cs` | 88/88 (100%) | 60/60 (100%) | Passed |
| `MetadataInspectorProgram.cs` | 116/116 (100%) | 46/46 (100%) | Passed |
| `NegativeControlsProgram.cs` | 71/71 (100%) | 10/10 (100%) | Passed |

The 98% gate rejected three coherent product-report controls: zero execution counts at 0/8 lines, a report with the selected file absent, and a report with unusable branch counts. The complete-tool gate independently rejected the analogous zero-hit, missing-file, and unusable-branch controls. Passing controls bracketed every coverage-report mutation. Tool self-tests passed 3/3 before the final 275/275-line and 116/116-branch measurement.

All thirteen source mutations compiled and reached the intended selected declaration, implementation-metadata, or symbolic-IL comparison. Each comparison failed between passing canonical controls: sealed type, renamed constructor parameter, nullable URI metadata, null rejection, integer clamping, swapped integers, explicit URI storage, missing private setter, readonly explicit field, removed debugger display, changed debugger display, extra public member, and emitted conditional suppressions. Exact symbolic IL rejected null rejection, integer clamping, and swapped integers, so mutant execution was unnecessary.

## Metadata, IL, resources, callers, and package

Raw selected profiles were retained for the official WPF reference and runtime assemblies, four clean downstream source actors, and four package actors. The selected public shape agrees with the official seven-row reference view and is independently exercised by the exact reflection tests and genuine-reference caller. Each candidate's complete selected runtime block, including private fields, private setters, compiler markers, debugger blob, constructor calls, and accessor field operands, matches the official runtime. The comparison excludes complete-assembly identity and resources before the selected block and excludes numeric tokens, RVA, and MVID; it preserves every selected field, property, method, parameter, and instruction row in emitted order. All eight ordered runtime acceptance diff files are empty.

The test matrix actors and clean downstream/package actors have distinct complete assembly hashes because their SourceLink and build contexts differ. The 56 test executions and four source callers remain bound to the retained matrix actors. Ordered metadata, mutations, exact-base resource comparison, and package-source bytes remain bound to the clean downstream actors. Package callers and package genuine-reference replays remain bound to the extracted package actors, which are byte-identical to the downstream actors.

The unchanged caller compiled once against only the pinned WPF reference assembly, then replayed successfully against all four retained matrix actors and all four extracted package actors. Each isolated package caller restored from the fresh 45-package local feed, built, and ran successfully for its target. Receipts bind the loaded `PresentationCore.dll` hash to the matching actor under test.

The technical-closure normal package has 67 entries and 60 `lib/` assets: one primary `PresentationCore.dll`/XML pair per target plus 52 unchanged satellite resource assemblies across 13 cultures per target. It contains no PDB or validation payload. Each primary DLL/XML pair is byte-identical to its clean downstream source actor. The separately pinned current-main package preserves that inventory while binding the admission-base actors. Both package inventories and SHA-256 values are pinned in [PINS.md](PINS.md).

The carrier adds no resource source file, manifest resource, satellite, resource name, lookup call, or native call. Per-target manifest rows and bytes match the exact-base baseline.

## Result ledger and claim boundary

[ROOT-RESULTS-PENDING.md](ROOT-RESULTS-PENDING.md) is retained at its prepared path and now contains the receipt-backed accepted ledger. The downstream component manifest binds 232 retained files and excludes only itself. The final cohort `MANIFEST.sha256` uses repo-root paths to bind every intended staged XamlSourceInfo cohort blob except itself; independent review records the manifest hash externally and rehashes every listed staged blob. Replayable `.sha256` files contain only repository-contained paths. External or temporary hash observations use explanatory `.hash-receipt.txt` files and are not presented as replayable manifests.

These results establish the selected public declarations, direct managed storage behavior, selected source/runtime private shape and debugger display, four-target Linux execution, whole-file product/tool coverage, caller compatibility, resource nondependency, and the inspected normal package surface.

They do not establish XAML/BAML parsing, compiler line-record production, source-info attachment or lookup, `VisualDiagnostics` behavior, URI or file access, rendering, native behavior, official Windows runtime execution, or whole-WPF parity.
