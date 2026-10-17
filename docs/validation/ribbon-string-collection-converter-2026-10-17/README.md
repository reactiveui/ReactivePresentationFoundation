# Ribbon StringCollectionConverter verification — 2026-10-17

The selected `System.Windows.Controls.Ribbon.StringCollectionConverter` contract has raw exact metadata agreement with genuine WindowsDesktop 10.0.13 reference metadata. All 175 scalar metadata mutation controls are rejected. One focused TUnit test passes on .NET 10.0.13; whole-file selected coverage is 26/26 executable lines and 20/20 branches (100% each). Focused and genuine-reference-compiled caller children exit zero without timeout.

The [usage guide](../../ribbon-string-collection-converter.md) explains culture separators, trimming, empty entries, nulls and base-converter fallback. This record covers the converter only. It establishes neither full Ribbon control parity nor layout, rendering or native Windows WPF execution.

The compact archive retains:

- `evidence/product/`: the selected converter source and project license, byte-compared with the retained frozen source snapshot.
- `evidence/harness/`: focused tests, shared scenarios, genuine-reference caller, two-argument caller host, complete metadata harness, official source guidance and whole-file coverage scope.
- `evidence/metadata/`: complete declared public/protected reference and product metadata plus raw comparison and 175-mutation receipt. Raw equality holds even though the comparator supports nullable encoding normalization while retaining effective nullability.
- `evidence/execution/`: actual bounded launcher results, stdout/stderr, TUnit report, raw Cobertura report, scoped coverage receipt and gate. Caller output identifies the actual frozen actor and reference-compiled caller. Whole-assembly percentages are not the selected denominator.
- `evidence/provenance/`: seven-module identity receipt, a selected PDB document receipt and its single source document, scoped root/frozen source comparison, runner hashes and after-check. The root PDB review verified all seven module identities and 1,027 source checksums; the unrelated source documents and all DLL/PDB binaries are outside this capsule. The combined runner wrapper returned exit 1 for bookkeeping; both test children returned zero and the independent after-check reports 311/311 hashes PASS.
- `evidence/utilities/`: actual bounded launcher, PDB reviewer and coverage gate sources.
- `evidence/build/`: strict .NET 8, 9, 10 and 11 Ribbon logs, each zero warnings and zero errors, supporting compilation only.

The actual actor is `/tmp/parity-v1044-actor`; its Ribbon identity and SHA-256 agree with the v1035 metadata actor and actual caller binding. The original build source root is `/tmp/rpf-parity-v1008`, retained as `/tmp/parity-v1044-sources`. Selected source bytes agree with the repository source and coverage receipt. This does not claim a build of current HEAD. Absolute temporary paths in raw receipts remain provenance.

`SHA256SUMS` inside the archive verifies every retained evidence file. The adjacent archive checksum verifies the archive; the outer `SHA256SUMS` verifies this README and both archive files. The archive was independently extracted into a fresh directory and every inner checksum checked. Documentation assembly performed no builds, tests or Git operations.
