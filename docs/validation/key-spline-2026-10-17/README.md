# KeySpline verification — 2026-10-17

The selected `System.Windows.Media.Animation.KeySpline` and `System.Windows.KeySplineConverter` contracts have raw exact metadata agreement with genuine WindowsDesktop 10.0.13 reference metadata. All 442 KeySpline and 175 converter scalar metadata mutation controls are rejected. Three focused TUnit tests pass on .NET 10.0.13; whole-file selected coverage is 203/203 executable lines and 84/84 branches (100% each).

The [usage guide](../../key-spline.md) explains numerical tolerance, mutable and frozen thread behavior, conversion grammar, formatting and source quirks. This record establishes bounded computational API behavior. It does not establish renderer, animation scheduling, native Windows execution or whole-framework parity.

The compact archive retains:

- `evidence/product/`: four selected C# files and the two-key neutral plus 13 translated spline resource files. Source hashes agree with the coverage receipt. Token errors reuse the separately retained collection cohort's exact two resource keys; XML resources have no executable coverage denominator.
- `evidence/harness/`: focused tests, shared scenarios, genuine-reference caller, caller host, metadata harness and licensed official WPF v10.0.0 source/resource guidance. The retained `Oracle` project has not been built or run in this verification.
- `evidence/caller/`: genuine-reference-compiled shared caller replay against the replacement actor; bounded child exit zero, with raw diagnostic and numerical stdout. This executes candidate behavior, not Windows WPF.
- `evidence/metadata/`: complete declared public/protected reference and product metadata, raw comparison receipts and mutation results for the two selected types. Raw equality holds even though the comparator also supports normalizing nullable encoding while preserving effective nullability.
- `evidence/execution/`: actual bounded launcher receipt and stdout/stderr, TUnit report, raw Cobertura report, scoped coverage receipt and gate. Child exit is zero. The independent numerical oracle uses 10,000 samples and absolute tolerance 0.0031. Whole-assembly percentages in stdout include unrelated code and are not the selected denominator.
- `evidence/provenance/`: actor and runner identities, runner after-check, selected PDB document receipt and only the four relevant source documents. The root review verified seven module identities and all 1,027 source checksums; the other documents and all DLL/PDB binaries are deliberately outside this compact capsule.
- `evidence/utilities/`: actual launcher, PDB reviewer, metadata comparator and coverage gate sources.
- `evidence/build/`: strict .NET 8, 9, 10 and 11 build logs, each zero warnings and zero errors, supporting compilation only.

The actual actor is `/tmp/parity-v1044-actor`; its PresentationCore is byte-identical to the v1026 metadata actor. The original build source root is `/tmp/rpf-parity-v1008`, with retained snapshot `/tmp/parity-v1044-sources`. Source checksums and PE/PDB identity tie the evidence to those artifacts. Other cohorts continued working in the repository; this record does not claim a build of current HEAD. Absolute temporary paths in raw receipts remain provenance.

`SHA256SUMS` inside the archive verifies every retained evidence file. The adjacent archive checksum verifies the archive, and the outer `SHA256SUMS` verifies this README plus both archive files. Documentation assembly performed no builds, tests or Git operations.
