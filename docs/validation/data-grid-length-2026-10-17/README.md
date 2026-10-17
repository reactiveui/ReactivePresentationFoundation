# DataGridLength actual-assembly validation — 2026-10-17

The root-verified v272 actual PresentationFramework actor passes strict metadata comparison and exact replay of all **10,784 original frozen genuine public observations: 2,743 returns and 8,041 expected API throws**, with no differences and no platform-blocked rows. Whole-file coverage is **100/100 lines and 82/82 branches** across the two new product source files, exceeding the required 98% in both dimensions both jointly and separately.

| Check | Recorded result | Evidence |
| --- | --- | --- |
| Strict Release PresentationFramework .NET 10 build | PASS, zero warnings/errors, 51.96 seconds | `evidence/build/build.log` |
| All PresentationFramework sources and captured build inputs/dependency DLL guards | PASS, unchanged across build | `evidence/build/{sources,inputs}-before.sha256`, corresponding `-after-check.txt` |
| Actual metadata | PASS, 39 declared public member rows, no differences, `sourceDeclaredOwnerExempt: false` | `evidence/build/metadata-actual.json.gz`, `metadata-comparison.json`, [inventory](member-inventory.md) |
| Frozen observation replay | PASS, exactly 10,784 unique original cases | `evidence/runtime/coverage-audit.json.comparison.json.gz`, full candidate JSON |
| DataGridLength whole file | 41/41 lines, 32/32 branches | `evidence/runtime/coverage-gate.json.gz` |
| Converter whole file | 59/59 lines, 50/50 branches | Same gate; full unfiltered `coverage.cobertura.xml.gz` |
| PDB executable start points | Every start point present; no uncovered scoped lines | Same gate |
| Identity and execution provenance | Full before/during/after SHA, MVID, PDB/source guards; live parent process PPID/start-ticks lineage PASS | Runtime audit, manifest, process-tree and restoration receipts |
| Metadata helper | Independent canonical reproduction, strict self-comparison and 18 mutation controls | `evidence/metadata-helper/`, including `controls/control-receipt.json.gz` and `reproduction-receipt.json.gz` |

The runtime run is one actual, unfiltered TUnit collection; its Cobertura report is retained intact, including broader collection totals as context. Coverage acceptance applies to both entire new files, not to the entire assembly. Expected API exceptions are oracle outcomes, not failing test cases. Source-guided near-one-star formatting assertions are separate from the frozen genuine observations and do not enlarge or replace that oracle. The original caller matrix and its ordered IDs remain frozen under `inputs/frozen-v244/`; the repository's `validation/DataGridLengthParityV239/FrozenV244` is unchanged.

The 39 rows comprise 34 struct member rows (three constructors, nineteen methods including accessors and twelve properties) and five converter rows (one constructor and four overrides). Two type records retain assembly ownership, attributes, layout, interfaces and mappings in addition to those members. The canonical metadata hash and original artifact hashes are retained in `evidence/uncompressed-originals.sha256`; compressed copies preserve their uncompressed bytes.

## Actor and scope

The actual actor is `/workspace/scratch/datagrid-length-v272/actor`, and the actual extraction is `artifacts/datagrid-length-actual-v272`. Its PresentationFramework DLL SHA-256 is `694dd41319d47d11d0b3e6ec82100d08818b3a251b4a6753f11b004641352ea3`; MVID is `6939c437-0619-47ca-9350-ab7c00544cda`. The paired PDB SHA-256 is `97110e7aa065821c0e2200c02667339c1865b5eb7049cc7775bf38fda536afdb`. The original full Cobertura SHA-256 is `529fbfbb47ec890584dd3a99d1705058e202a16e1d9174f17f71710ed59d38a5`.

This actor composition includes uncommitted writer/XML source dependencies. It is an accepted actual new PresentationFramework scope, not clean-main, full-WPF, all-TFM or package acceptance. It establishes DataGridLength and converter behavior, not DataGrid control implementation, layout or rendering. No repository-wide API inventory is refreshed by this receipt.

## Retention and verification

`inputs/scoped-sources.tar.gz` contains exactly the two actual new source files, with deterministic archive metadata; `inputs/scoped-sources.sha256` records their original bytes. Runtime raw candidate observations, TUnit results, full Cobertura, metadata, control logs and guard receipts are compressed without changing their uncompressed content. Build logs and original build guards are copied byte for byte. No product DLL/PDB or bin/obj tree is included.

From this directory, run `sha256sum -c SHA256SUMS` to verify all retained files except the manifest itself. From the repository root, run `sha256sum -c docs/validation/data-grid-length-2026-10-17/inputs/scoped-sources.sha256` to compare live product sources with the snapshot. Absolute original paths inside receipts describe the recorded run; they are not portable reproduction paths. See the retained [actual validation harness](../../../validation/DataGridLengthActualV246/READY.md), [metadata helper](../../../validation/DataGridLengthMetadataV244/README.md), [frozen replay](../../../validation/DataGridLengthParityV239/FROZEN-REPLAY-V244.md), and [consumer guide](../../data-grid-length.md).

This documentation curation ran no product builds, tests or validation harness and changed no product source or frozen oracle.
