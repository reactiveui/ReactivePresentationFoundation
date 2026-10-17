# MenuScrollingVisibilityConverter verification — 2026-10-17

The selected `System.Windows.Controls.MenuScrollingVisibilityConverter` and `System.Windows.Data.IMultiValueConverter` contracts have raw exact metadata agreement with genuine WindowsDesktop 10.0.13 reference metadata. Independent mutation controls reject all 124 converter and 118 interface scalar mutations. Six focused TUnit tests pass on .NET 10.0.13. Whole-converter coverage is 25/25 executable lines and 30/30 branches (100% each); the declaration-only interface has zero executable lines and branches (N/A).

The [usage guide](../../menu-scrolling-visibility-converter.md) explains operand validation, short-circuit and parsing order, invariant parameter parsing, percentage clamps, floating-point tolerance and sentinels. This is scalar converter/interface evidence; it establishes neither a MultiBinding engine nor menu integration, layout, rendering or native Windows WPF execution.

The compact archive retains:

- `evidence/product/`: both selected sources and project license, byte-compared with the frozen source snapshot.
- `evidence/harness/`: focused tests, genuine-reference caller, two-argument caller host, full metadata harness, official source guidance and coverage settings. Coverage selects the whole converter file without line ranges.
- `evidence/metadata/`: complete declared public/protected reference and product metadata, raw equality and independent mutation receipts. Although the comparator supports nullable encoding normalization while preserving effective nullability, both raw comparisons are equal.
- `evidence/execution/`: actual bounded focused and caller launcher receipts and stdout/stderr, TUnit report, raw Cobertura report and scoped coverage gate. Both corrected children exit zero without timeout. The genuine-reference-compiled caller identifies the frozen replacement actor and preserves the interface and exact unset sentinel identity. Whole-assembly percentages are not the selected denominator. A rejected caller launch exited 134 because its required two CLI arguments were omitted; its receipt is retained separately as harness invocation failure, not product failure.
- `evidence/provenance/`: six-module identity receipt with two selected PDB document rows and their retained source documents, scoped root/frozen byte comparison, full runner hashes and after-check. The root PDB review verified all six module identities and 1,026 source checksums; unrelated source documents and every DLL/PDB binary are outside this capsule. The four-scope focused wrapper exited 1 because unrelated exception tests failed; this scope's child exited zero and full runner before/after hash checks passed.
- `evidence/utilities/`: actual bounded launcher, PDB reviewer, coverage gate and focused wrapper sources.
- `evidence/build/`: strict PresentationFramework .NET 8, 9, 10 and 11 logs, each zero warnings and zero errors, supporting compilation only.

The actual actor is `/tmp/parity-v1089-actor`; its PresentationFramework identity and SHA-256 agree with the v1065 metadata/PDB receipts and actual caller binding. The original build source root is `/tmp/rpf-parity-v1008`, retained as `/tmp/parity-v1089-sources`. Selected source bytes agree with repository sources and the converter coverage receipt. This does not claim a build of current HEAD. Absolute temporary paths in raw receipts remain provenance.

`SHA256SUMS` inside the archive verifies every retained evidence file. The adjacent checksum verifies the archive; the outer `SHA256SUMS` verifies this README and both archive files. The archive was independently extracted into a fresh directory and all inner checksums verified. Documentation assembly performed no builds, tests or Git operations.
