# Nullable dependency-property calls: validation receipt

The worker was created at `c2f27782513b552a9b82017a9f60c077cf0802c8`; the required locked fast-forward pull selected published parent `849136e1f68f0d449ba5ef2bf0a0d914881d6fa2`. The candidate compiles that parent's Application lifetime changes. Product changes are restricted to 16 public declaration islands in six files. Bodies and private annotations remain enabled and unchanged.

The selected-contract before baseline is the historical, coherent 18-product closure retained by the current-value worker. Its WB/PC and selected FE/FCE/Freezable/TextElement sources match this parent. Its whole PresentationFramework source is historical: Application.cs, ApplicationConstruction.cs and PresentationRuntime.cs differ at the pulled parent. The old 950 source ledger also predates a separately rebuilt facade; the facade's own source ledger matches this parent. These distinctions are retained in the guard reports, rather than calling the historical full closure source-identical to 849.

Public WPF reference metadata and XML only were inspected. No Microsoft implementation bodies were read or executed. Metadata uses WPF 10.0.13, alongside the recorded resolved genuine compile references.

The exact shared source passes strict genuine WPF compilation and initially fails actual RPF SDK compilation with 25 nullable compiler diagnostics. It includes the ordinary `(int)GetValue(dp)` wrapper failure. Before editing product source, its genuine DLL and physical source/project files were frozen. The candidate SDK compiles the same source, and the same genuine DLL is used for the runtime observations.

There are 192 resolved nullable positions across eight static target types, with inherited positions intentionally repeated. The historical baseline has 104 mismatches; the candidate has zero. Raw metadata includes CLR flags and custom attributes; the separate before/after shape check removes only nullable compiler carriers and compares their effective states separately. It preserves the existing virtual-slot debt instead of claiming it matches WPF.

Source preservation covers 336 RPF bodies/initializers across the six files. The independent emitted-IL comparison covers 439 methods and constructors on the five affected types, resolving metadata operands symbolically and including locals and exception regions. Both checks report zero changes and zero additions. No execution optimization or microbenchmark claim is made for this annotation-only repair.

Final strict build, caller and serial regression results are recorded in `records/`. Linux results do not establish native Windows or macOS execution. Combined-main validation remains the orchestrator's separate gate. Existing thread, frozen-object, expression/current-value and ownership regressions are exercised by fresh affected test actors; no assertions or test source are changed in this feature.

| Gate | Result |
| --- | --- |
| Genuine WPF strict caller | 0 warnings, 0 errors (19.00 s) |
| Historical selected-contract SDK caller | 25 compiler errors: CS8603, CS8604, CS8605 and CS8625 |
| Candidate actual RPF SDK, unchanged caller | 0 warnings, 0 errors (18.76 s) |
| Strict WB / PC / facade / PF builds | 0 warnings, 0 errors (5.18 / 20.66 / 4.96 / 38.77 s) |
| Fresh WB / PF test actor builds | 0 warnings, 0 errors (9.61 / 92.13 s) |
| Frozen genuine DLL on before and candidate RPF | `Observe()` returns true on both |
| Fresh WindowsBase regressions, serial | 203 passed, 0 failed, 0 skipped (3.640 s) |
| Fresh presentation regressions, serial | 1488 passed, 0 failed, 0 skipped (16.338 s) |

All product and fresh actor builds used `-m:1 -nr:false -p:UseSharedCompilation=false -p:BuildProjectReferences=false -warnaserror`, with MSBuild server reuse disabled. Actual SDK and genuine fixtures retained analyzers, nullable analysis and warnings-as-errors. The implementation compiler lane was sequential. Explicit serial test execution used `--maximum-parallel-tests 1`; this receipt makes no claim that every parallel test combination is deterministic.

Build outputs and ignored evidence reside under `/tmp` via worktree-local output symlinks because `/workspace` was nearly full. The first WB attempt hit MinVer's Git-directory check when the whole generated-source directory was symlinked. The successful normal build kept generated source inside the Git worktree and redirected only generated output directories. No product/build-source changes or warning suppressions were introduced to accommodate this environment. Historical source/provenance guard differences and this failed infrastructure attempt remain in the raw evidence inventory.
