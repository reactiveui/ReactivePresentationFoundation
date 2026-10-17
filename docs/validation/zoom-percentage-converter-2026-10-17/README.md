# ZoomPercentageConverter evidence — 2026-10-17

The final selected `System.Windows.Documents.ZoomPercentageConverter` contract has raw exact metadata agreement with the genuine 10.0.13 reference, rejects all 118 scalar metadata mutation controls, and passes five focused product tests on .NET 10.0.13. The genuine-reference-compiled caller executes within those tests. This is bounded API evidence, not whole-framework parity or Windows WPF behavior execution.

## Retained evidence

- `evidence/product/ZoomPercentageConverter.cs`: selected product source, matching the focused coverage receipt's source hash.
- `evidence/harness/ZoomPercentageConverterParityV923/`: C# harness and genuine v10.0.0 source guidance with license.
- `evidence/metadata/`: final actor v966 complete reference and product declared public/protected metadata, comparison, and `V945FullMetadataMLC` utility source. Comparison is raw exact as well as semantically exact; normalization permits nullable encoding differences while preserving effective nullability. All 118 scalar leaf mutation controls fail comparison.
- `evidence/execution/`: final v973 launcher receipt, raw stdout/stderr, TUnit report, raw Cobertura report and scoped coverage receipt/gate. Child exit is 0; five tests pass. Selected-file coverage is 40/40 executable lines and 42/42 branches (100% each). Whole-assembly percentages in stdout include unrelated code and are not the selected-file denominator.
- `evidence/actor-v966.sha256`: final frozen actor artifact identities; metadata identifies `PresentationFramework.dll` SHA-256 `bfb598881b3006b73dae270f85e0fb3a244fa79e76fc48823ac945ed7882cff6`.
- `evidence/execution/identities.sha256`: final runner, caller, selected assemblies, and official reference identities. Runner DLLs/PDBs are omitted from the capsule.
- `evidence/provenance/`: final actor before/after identity verification, six-module PDB identity and all 1,001 document checksum review, plus receipts and rejection checks for three actual negative controls (altered PDB checksum, identity, and source). The JSON review records document hashes and retained source paths; the full 1,001-source snapshot is outside this compact API capsule.
- `evidence/utilities/`: actual bounded process launcher, coverage gate, and PDB review C# utility sources.
- `evidence/build/`: strict final .NET 10 v966 and .NET 8/9/11 build logs, all zero warnings and zero errors. Prior v956 managed/facade logs and the v950 actor manifest remain valid historical evidence, superseded for final actor identity. Builds support compilation, not behavior acceptance.

The coverage receipt records the frozen source path and SHA-256 `dff665713567b4eb29208dd7b7f22ee446292da2c549b1b0d9ca820667954eb2`; absolute temporary paths in original receipts are preserved as provenance. Reference-compiled calls verify actual shared `DependencyProperty.UnsetValue` identity, culture behavior, formatting, and parsing. They do not execute the genuine Windows implementation. Behavior guidance is genuine v10.0.0 source; exact metadata is genuine 10.0.13 reference metadata. The producer snapshot predates the upstream build-SDK merge at `6649ae0a`; this evidence identifies the selected source and actor through hashes and PDB checks, and does not claim that the producer source equals current HEAD.

## Scope and limits

Formatting uses `CurrentCulture`, independently of the supplied culture argument. Reverse string conversion uses the supplied culture, preserves the canonical one-character percent trimming for patterns 0/1/2, leaves pattern 3 unsupported for symbol removal, and retains NaN/infinity behavior. Full DocumentViewer integration, rendering, broad suite acceptance, and whole-PresentationFramework parity are outside this evidence.

No builds, tests, or Git operations were performed while assembling this documentation. The capsule preserves existing run outputs. `SHA256SUMS` covers the retained evidence; the adjacent archive checksum covers the compact source-and-evidence archive.
