# ThemeMode verification — 2026-10-17

`System.Windows.ThemeMode` and `System.Windows.ThemeModeConverter` have raw exact metadata agreement with genuine WindowsDesktop 10.0.13 reference metadata. All 340 value-type and 179 converter scalar mutation controls are rejected. Three focused TUnit tests pass on .NET 10.0.13. Selected whole-file coverage is 25/25 executable lines and 16/16 branches (100% each).

The [usage guide](../../theme-mode.md) explains value semantics, the default/explicit-None hash quirk, direct object conversion and the non-invokable descriptor. Evidence covers values and conversion only, not Application/Window theme activation, Fluent resources, rendering, native Windows execution or whole-framework parity. Genuine reference assemblies are used for compilation and metadata inspection, not execution.

The compact archive retains:

- `evidence/product/`: both selected C# files, byte-compared with the frozen source snapshot; hashes agree with the coverage receipt.
- `evidence/harness/`: focused tests, shared genuine-reference caller, caller host, metadata harness and licensed official WPF v10.0.0 source/provenance.
- `evidence/metadata/`: complete raw reference/product declared public/protected metadata, comparisons and mutation results. Both comparisons report raw equality, beyond the comparator's supported nullable-encoding normalization.
- `evidence/execution/`: actual bounded launcher receipt/stdout/stderr, three-test TUnit report, raw Cobertura report, scoped coverage receipt and gate. Child exit is zero. Whole-assembly coverage in stdout includes unrelated code and is not this denominator.
- `evidence/caller/`: genuine-reference-compiled caller replay against the replacement actor; caller and launcher exit zero.
- `evidence/provenance/`: actor/runner hashes, runner recheck, full root PDB review summary and scoped PDB document receipt with only two selected source documents. The root review verified seven module identities and all 1,027 source checksums. DLL/PDB binaries and unrelated source closure are excluded.
- `evidence/build/`: strict .NET 8, 9, 10 and 11 PresentationFramework build logs, each with zero warnings/errors, supporting compilation only.

The actor is `/tmp/parity-v1044-actor`; original build source root is `/tmp/rpf-parity-v1008`, retained as `/tmp/parity-v1044-sources`. Selected repository source bytes match that snapshot. PE/PDB identities, source checksums and actual execution receipts tie results to frozen artifacts; no build of current HEAD is claimed. Absolute temporary paths in raw receipts remain provenance.

The combined runner wrapper returned exit 1 during bookkeeping. The retained selected child receipt reports exit zero; the fresh runner SHA recheck passed 311/311 entries. The wrapper exit is not represented as a successful combined invocation.

`SHA256SUMS` inside the archive verifies every retained evidence file. The adjacent archive checksum verifies the archive; the outer `SHA256SUMS` verifies this README and both archive files. A fresh extraction independently verified the inner manifest. Documentation assembly performed no builds, tests or Git operations.
