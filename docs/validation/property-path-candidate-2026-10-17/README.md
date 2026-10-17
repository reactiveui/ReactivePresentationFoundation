# PropertyPath candidate validation — 2026-10-17

**Status: verified isolated net10 candidate; migration HOLD.** The candidate lives in `/workspace/rpf-wb-stageb-v135`, outside the main source tree. This package records existing validation results; it does not announce shipped support, certify every API, or establish readiness for the full WindowsBase migration.

The isolated strict net10 build succeeded with **0 warnings and 0 errors**. The unchanged v140 canonical caller now passes, including the PropertyPath constructor call that previously failed. The legacy caller, its extension entry point, and the old nested-carrier caller also pass. The preserved legacy string constructor is intentional.

## Current evidence

| Check | Recorded result | Retained evidence |
|---|---|---|
| Isolated strict net10 build | PASS, 0 warnings / 0 errors | `evidence/net10-propertypath-v199-build.log` |
| Strong metadata for PropertyPath and PropertyPathConverter | PASS with the exact legacy-constructor allowance; 12 canonical public member rows plus one legacy constructor = 13 actual rows | `evidence/root-v197/{canonical,actual-v199,comparison-v199}.json` |
| Exact strict metadata comparison | Expected rejection, exit 2: declared member row count differs from immutable profile inventory | `evidence/root-v197/strict-root-v211.{stdout.txt,stderr.txt,exit.txt}` |
| Full unchanged v140 canonical caller | PASS; caller unchanged | `evidence/callers-v199/full-canonical.json` |
| Legacy, legacy extensions, old nested carriers | All PASS; callers unchanged | Other JSON receipts under `evidence/callers-v199/` |
| Frozen source-guided replay | All 231 observations pass: 73 parent + 144 converter + 6 legacy + 8 supplement | `evidence/coverage-v201/coverage-audit.json` |
| Collector integrity and restoration | Exit 0; no timeout; files, sources and manifest unchanged; bindings restored; all observations present | `evidence/coverage-v201/coverage-restoration.json` |
| Whole selected-file coverage | PASS; every file meets 98% lines and branches | `evidence/root-v197/coverage-gate-v201.json` |

Metadata snapshots contain two type records. The 12/13 counts above count their constructors, methods and properties, not the two outer type records. Strong metadata comparison is scoped to this pair; it is not a claim of 100% API compatibility. The legacy-allowance comparison records `sourceDeclaredOwnerExempt: false`.

The supplied `strict-comparison-v199.json` was zero bytes when this package was assembled. It is preserved exactly as received as a historical capture, not as proof of rejection. The root's separate v211 strict replay supplies durable stdout, stderr and exit status: exit 2 with `Declared member row count differs from immutable profile inventory: System.Windows.PropertyPath`. That expected rejection of the extra legacy constructor must not be confused with the successful comparison using the explicit constructor allowance.

## Coverage and limits

The same unfiltered collector run contains all 231 source-guided observations. The test platform reports **one successful aggregate test**, while the audit enumerates the 231 underlying observations. These are not 231 genuine WPF matches.

| Whole source file | Covered executable lines | Covered branches |
|---|---:|---:|
| RPF.WindowsBase/PropertyPath.cs | 121 / 122 (99.18%) | 118 / 118 (100%) |
| RPF.PresentationFramework/PropertyPathConverter.cs | 60 / 60 (100%) | 40 / 40 (100%) |
| RPF.PresentationFramework/PropertyPathTextConversion.cs | 114 / 114 (100%) | 90 / 90 (100%) |
| RPF.PresentationFramework/PropertyPathTextConversion.Parsing.cs | 105 / 105 (100%) | 92 / 92 (100%) |
| **Total selected files** | **400 / 401 (99.75%)** | **340 / 340 (100%)** |

Every selected file has `ranges: null`: the gate uses whole files rather than selected line spans. Only reported executable lines and their branches enter the denominators. The one uncovered executable line is PropertyPath.cs line 226. The collector's much lower aggregate percentage for the entire loaded product is a different denominator and is retained in stdout and the full report.

The earlier v200 run covered 395/401 lines and 336/340 branches. Its global gate reported PASS, but **PropertyPathTextConversion.cs failed the per-file 98% requirement** with 109/114 lines (95.61%) and 86/90 branches (95.56%). Eight additional frozen public typed source-guided cases were added to the original 223 observations, producing the v201 whole-file result above. Both earlier gate records remain under `evidence/root-v197/`.

Genuine runtime evidence remains narrower: the converter has **30 passes and 114 platform-blocked attempts**; the parent has **0 passes and 73 blocked attempts**; the eight-case supplement has **0 passes and 8 blocked attempts**. In particular, supplement attempts encounter Dispatcher initialization requiring unavailable `user32.dll` before the tested operation. Blocked attempts supply no observed match for their assertions. Raw attempts and provenance are retained under `evidence/genuine/`.

## Provenance and retention

The validated actor is `/workspace/scratch/propertypath-v199-actor`. The v201 coverage actor retains the same product identities; its manifest and restoration receipt record the corresponding hashes and loaded bindings. The PresentationFramework DLL has SHA-256 `09209240003151ee68dd951b067bef03b1d1c4ffe9a50977a1660883429baed5`; its paired PDB has SHA-256 `4b733616920cc68b7c0d7d4cab318a159331ca2e3a788b00d9e2b5a0fac53174`.

`source/` preserves the four actual candidate source files, not the main-tree versions. The coverage gate records their original absolute paths and SHA-256 hashes. `actor/product-dll-pdb-v199.tar.gz` retains the PresentationFramework, WindowsBase and legacy RPF.WindowsBase DLL/PDB pairs only. The original full actor hash manifest is retained in `evidence/root-v197/actor-v199.sha256`; its absolute paths describe the original actor, not archive member paths.

`evidence/coverage-v201/coverage.cobertura.xml.gz` is the complete unfiltered report, compressed without changing its contents. Its uncompressed SHA-256 is `df6d078a325259c970f55c8cb272332f69dfe570a6fb98f15eb114038335b04f`. The collector manifest, audit, restoration receipt and both output streams sit alongside it. `evidence/frozen-harness-v201.tar.gz` retains the frozen replay harness, fixture callers and supplement records. Preparation-time count-proof and readiness files in that archive describe their original phase; the later collector audit and restoration receipt are the authority for the completed 231-observation run.

Evidence was copied from these existing locations:

- `/workspace/ReactivePresentationFoundation/artifacts/stageb-v138/net10-propertypath-v199-build.log`
- `/workspace/ReactivePresentationFoundation/artifacts/propertypath-root-v197/`
- `/workspace/ReactivePresentationFoundation/artifacts/propertypath-v199-callers/`
- `/workspace/scratch/propertypath-v201-receipts/`
- `/workspace/scratch/propertypath-v201-results/coverage/coverage.cobertura.xml`
- `/workspace/ReactivePresentationFoundation/validation/PropertyPathActualV201/`
- `/workspace/ReactivePresentationFoundation/validation/PropertyPathSupplementV201/`
- Parent/converter attempt records in `validation/PropertyPathContractV148/records/` and `validation/PropertyPathConverterParity/records/`.

This documentation pass did not rebuild or rerun product tests; it incorporated the root's separately supplied v211 strict metadata replay receipts. No active runtime tree was copied. `SHA256SUMS` covers every package file except itself. From this directory, run `sha256sum -c SHA256SUMS` to check retained bytes; `gzip -dc evidence/coverage-v201/coverage.cobertura.xml.gz | sha256sum` checks the original report hash. A checksum confirms retained content, not the truth of an assertion.

## Migration hold

Validation here is **net10 only**. The four-target-framework matrix and package graph/export validation remain open. Migration remains on HOLD, and this isolated candidate must not be described in a user guide as shipped or universally compatible.
