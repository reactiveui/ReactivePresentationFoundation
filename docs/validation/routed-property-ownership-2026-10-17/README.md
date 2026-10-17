# Routed-property ownership migration evidence — 2026-10-17

This record follows the [consumer guide](../../routed-property-typed-dispatch.md). `evidence.tar.gz` retains the frozen v1342 results, complete source snapshot and 1,054 extracted PDB documents, exact private caller/metadata fixtures, and generator v1358 receipts and fixtures. The paths below identify original execution locations; corresponding files are retained under `accepted` and `generator` in the archive.

| Check | Observed result | Working evidence |
| --- | --- | --- |
| Actual defining class metadata vs genuine PF10 | PASS: raw and semantic equality; 197 rejected leaf mutations | `/tmp/recovery-v1342-results/metadata-comparison-args.json` |
| Actual defining delegate metadata vs genuine PF10 | PASS: raw and semantic equality; 168 rejected leaf mutations | `/tmp/recovery-v1342-results/metadata-comparison-delegate.json` |
| Ownership, implementation and reference assemblies, net8/net9/net10/net11 | PF: two definitions, no forwards; PC: two forwards, no definitions | `/tmp/recovery-v1342-results/ownership-*.json` |
| Migrated whole class coverage | PASS: 11/11 lines; 0 branches (N/A) | `/tmp/recovery-v1342-results/generic-whole-source-coverage.json` |
| Original generator whole-source coverage | PASS: 55/55 lines, 38/38 branches | `/tmp/recovery-v1358-generator/whole-source-coverage.json` |
| Separate compiled nullability probe | PASS, exit 0: Before/After NotNull, Disabled Unknown | `/tmp/recovery-v1358-generator/metadata-probe/receipt.json` and `stdout.log` |

The strict PF and facade builds across all four target frameworks report zero warnings/errors, and the six-module PDB review verifies 1,054 sources. The unchanged `OldCaller-second` and `GenuineCaller-second` runs both exit 0. The former was compiled only against frozen v1314 PC without a PF reference. Caller hashes supplied for sealing are:

- Old PC caller: `C942DDCADAF1EFD2844F64F2ABF9EED5CCCF5B094E700E52B9E638CE02C75749`.
- Genuine PF caller: `A9236CD2CF1A22665FA236C10D64D583EE430C632F24FA89FE6075EE0F9860C1`.

New source must reference PF, and old binaries require the PF deployment closure. No PC/PF package cycle is accepted. SDK 8/9 input-forwarder versions and successful higher-version binding do not imply every caller has an exact PF10 AssemblyRef. This record does not claim full WPF or Thumb lifecycle acceptance. The original `6c960f1c` ownership failure remains preserved in the [historical seal](../routed-property-typed-dispatch-2026-10-17/README.md).

The final v1342 focused execution passed all five tests against the migrated closure. Actual product/caller execution used .NET 10.0.13; the metadata inspection tool used SDK 11's host. Earlier failed metadata builds and the incorrect first caller path are retained as history, not acceptance. The metadata tool was rebuilt for net11 after an explicit forced restore; this does not change the product target frameworks.

Root independently extracted the final archive, verified every inner SHA256, compared all ownership implementation/build inputs to the working tree, and rechecked frozen actor and caller hashes. Outer `SHA256SUMS` authenticates this README and archive; after extraction, verify its inner `SHA256SUMS` from the extraction directory. No DLLs, PDBs, signing keys, symlinks or bin/obj directories are archived. Generated PDB source documents are retained as neutral `.source` files.
