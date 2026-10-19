# Root execution corrections

The first `net8.0` owner build invoked the pinned SDK through its absolute executable path, but the repository's nested source generator invokes `dotnet` by command name. That child command exited 127 because the pinned SDK directory was absent from `PATH`; compilation reported zero warnings before this environment failure. The failed log is retained as `RPF.PresentationCore-net8.0-build-attempt1.log`.

Root added `/workspace/toolchains/dotnet` to the front of `PATH` and repeated the unchanged restore/build matrix. No source, project, threshold, analyzer, or test expectation changed.

The corrected environment then exposed repository analyzer `SST1201` on the packet's WPF-ordered source: the constructor followed the properties. During the initial attempt, root moved the unchanged constructor declaration and body before the unchanged properties. That temporary adaptation preserved the public API and behavior but changed selected method-table order; independent review later superseded it by restoring exact WPF order with conditional suppressions, as recorded below.

The temporarily reordered source retained one blank line immediately before the class closing brace. Repository analyzer `SST1508` rejected it. Root removed that blank line; no declaration, attribute, statement, IL, or API changed.

The first strict focused build found ten `SST1471` magic-number diagnostics and one `RCS1208` nesting diagnostic in the packet's new test file. Root introduced named constants for the unchanged test values and converted the nullability helper's conditional to an early return. Assertions, parameter cases, and tested semantics remain unchanged; no test suppression or project-policy change was added.

The first source-caller build found a packet relocation error: the mapped project still referenced `../caller/shared/Calls.cs`, while the mapped shared source is `../shared/Calls.cs`. Root corrected that relative include only. The caller source and project reference remain unchanged.

The relocated source caller then exposed strict analyzer findings in the new caller fixture: its top-level programs lacked the repository file header, its `Shared` namespace conflicted with a Visual Basic keyword, and its signed test literals were unnamed. Root added the standard three-line header, renamed only the validation namespace to `Consumer`, updated all three top-level callers, and introduced named constants without changing the values or pass/fail behavior.

The first canonical `net8.0` test-host build compiled the new source and dependencies, then exhausted the workspace while copying an existing browser runtime asset. Root retained the failure log, removed only ignored repository build artifacts and completed-agent temporary worktrees, recovered 9.5 GiB, and repeated the unchanged build cell.

The packet command skeleton forced `TargetFramework=net9.0` during restore. That global property incorrectly propagated into the repository's net8-only `SystemWindowsExtensionsOwner` build task, creating an assets file without its required net8 target. Root changed only the restore invocation to restore the declared project graph without a forced single-target global property; builds still select and verify each requested owner target explicitly.
## Net11 retry

The first isolated `SourceCaller` net11 build stopped with `MSB3191` because concurrent private agent builds exhausted the 32 GiB workspace. The compiler had emitted no source diagnostic. Root removed two completed, sealed BitmapMetadataBlob verification worktrees (about 3.5 GiB), retained the failed log as `SourceCaller-net11.0-build-attempt1.log`, and reran the same strict command.


## Final-base and independent-review corrections

Before technical closure, main advanced first to `46433f87b3a9acd88feabd6fee8138c9258215e6` and then through two MultiBinding commits plus the disjoint SpotLocation admission to technical-evidence base `63f06619edad5abc203ed51082151bf80dc444f0`. Root preserved the concurrent navigation additions while rebinding the XamlSourceInfo cohort and its technical-closure receipts to that exact base.

Independent review identified that the earlier analyzer adaptation had made the selected method-table order differ from the official runtime. Root restored the WPF property-then-constructor declaration order and placed conditional `SST1201` and `SST2241` suppressions on the constructor. A strict `net8.0` probe completed with zero warnings and errors, emitted no `SuppressMessageAttribute`, and produced an empty exact ordered selected-type diff against the official runtime. Final comparison therefore requires the selected field, property, method, parameter, and instruction block order; only numeric tokens, RVA, MVID, and complete-assembly identity/resource differences remain outside equality.

The final product source is SHA-256 `2488aaf4d1f5ebc00d38dc51711920d1b02b3bdb922ae04333960d413f5704d8`. The four-target matrix and all downstream receipts bind this source rather than the earlier constructor-first actor.

## Validation-tool corrections

The prepared tool sources produced repository analyzer failures. Root retained their command behavior while rewriting them into analyzer-clean named sources:

- `Tools/CoverageMutator/CoverageMutatorProgram.cs`;
- `Tools/MetadataInspector/MetadataInspectorProgram.cs`;
- `Tools/NegativeControls/NegativeControlsProgram.cs`.

Their projects and `changed-lines-tools.json` name those exact files. Strict tool/self-test builds complete with zero warnings and errors, 3/3 self-tests pass, and the three complete sources reach 275/275 executable lines and 116/116 branches. Earlier unsuccessful coverage iterations remain nonacceptance diagnostics; `tools-v4` is the accepted measurement.

The final mutation ledger in `Evidence/downstream-v3948/` classifies null rejection, integer clamping, and swapped integers as symbolic-IL controls. Exact ordered symbolic IL rejects each mutation, so no mutant execution result is claimed. The remaining ten mutations reach their selected declaration or implementation-metadata comparison. All thirteen compile and inspect successfully before their intended comparison rejects them.

## Build-receipt format

The prepared root ledger requested a binary log for every target and project. Final admission instead retains sixteen strict text build logs, sixteen evaluated-project JSON receipts with empty stderr, and per-target actor hashes. Those artifacts bind the analyzed inputs and outputs while avoiding sixteen large binary logs. They supersede the prepared binlog field; this record does not claim that the planned binlog schema was met.

## Evidence disposition

The clean downstream closure supersedes the provisional root metadata, mutation, resource, package, package-caller, and genuine-caller outputs. Those provisional paths were removed instead of retaining two plausible acceptance sets. The retained `root-v3907` evidence supplies the technical-base build/evaluation actors, 56 selected test executions, four source callers, product/tool coverage, and integration corrections. `downstream-v3948` supplies exact ordered metadata/IL, 13 mutations, same-context resource comparison, both genuine-reference replay sets, the technical-closure package, and package callers.

The downstream `MANIFEST.sha256` covers its 232 other files using repository-root paths and has SHA-256 `e3e91820dc7886965d9f38db57195e17ac13a2e9ba85fd09da1347d037c816aa`. The final cohort manifest additionally covers retained matrix evidence, production/tests/tools, and documentation; it excludes only itself.

## Current-main admission rebase

After full technical closure, main advanced through `24a49805e9f5f0bd03f2f229aecb8f4335cbbd1c` to admission base `9e6437862e2ccd993010d917df9a687dec515d72`. The first commit adds a conditional CA1721 suppression to `Transform3D.Value`; the second adds collection-view and binding work. Neither changes the accepted `XamlSourceInfo` source, test, fixture, tools, or official WPF inputs.

The private `current-main-v3952` successor rebuilt the owner and focused fixture strictly on all four targets, passed 7/7 focused cases per target, recollected 8/8 whole-file product coverage, and compared every current actor to the exact 65-line emitted-order official-runtime block. Source callers, a fresh genuine-reference caller, and package callers passed for all four current actor hashes. A normal `.834` package retains the sealed 67-entry/60-`lib` inventory and byte-matches each current actor.

The `Transform3D.cs` checksum changes complete deterministic actor and package bytes, while the selected `XamlSourceInfo` metadata, symbolic IL, direct behavior, and coverage remain unchanged. The compact successor is retained under `Evidence/current-main-v3952/`; it references the technical-closure mutation, resource, tool-coverage, and negative-control evidence rather than duplicating it.

The first metadata-helper invocation overlapped a retry after the execution transport returned early. Both outputs were quarantined and excluded; the successor retains only a fresh sequential build and extraction. A package-caller attempt that globally shared the owner and caller intermediate path was likewise excluded; only the corrected project-local intermediate run is retained. All external or omitted-path hash observations use `.hash-receipt.txt`, while `.sha256` remains reserved for repo-contained replayable manifests.
