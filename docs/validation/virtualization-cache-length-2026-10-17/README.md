# VirtualizationCacheLength actual-assembly validation — 2026-10-17

The root-verified v284 actual PresentationFramework actor passes strict metadata comparison and exact replay of all **1,696 original frozen genuine public observations: 531 returns and 1,165 expected API throws**, with no differences. Whole-file coverage is **75/75 lines and 60/60 branches**, meeting the required 98% in both dimensions jointly and separately for both new files.

| Check | Recorded result | Evidence |
| --- | --- | --- |
| Strict Release PresentationFramework .NET 10 build, v281 | PASS, zero warnings/errors, 49.98 seconds | `evidence/build/build.log` |
| PresentationFramework source and build-input/dependency guards | PASS, unchanged across build | `evidence/build/{sources,inputs}-before.sha256` and corresponding `-after-check.txt` |
| Actual metadata, v284 | PASS, 17 member rows, no differences, `sourceDeclaredOwnerExempt: false` | `evidence/actual/metadata-actual.json.gz`, `metadata-comparison.json` |
| Frozen observation replay | PASS, exactly 1,696 unique ordered original IDs | `evidence/runtime/coverage-audit.json.comparison.json`, full candidate JSON compressed beside it |
| VirtualizationCacheLength whole file | 17/17 lines, 10/10 branches | `evidence/runtime/gate.json` |
| Converter whole file | 58/58 lines, 50/50 branches | Same gate |
| PDB executable start points | Every start point represented; no uncovered scoped lines | Same gate |
| Identity and execution provenance | Full-byte SHA/MVID, paired source checks, live PPID/start-ticks lineage, restoration PASS | Audit, manifest, process-tree and restoration receipts in `evidence/runtime/` |
| Focused runner and launcher builds | Zero warnings/errors; 10.48 and 3.61 seconds | `evidence/actual/{focused,launcher}-build.log` |
| Metadata helper | Canonical twice byte identical, both strict self-comparison modes; 26 negative controls independently rerun in both modes, five unsupported arguments and expected-hash pin control | `evidence/metadata-helper/reproduction-receipt.json.gz`, `controls/control-receipt.json.gz` |

The runtime run is one actual, unfiltered TUnit collection. Expected API exceptions are oracle outcomes, not failing tests. Only recursive exception stacks are omitted in cloned portable comparison nodes; frozen raw observations and candidate output retain the original exception details. The immutable FrozenV264 inventory pin is `f42931bea382bba74dccb15c2440bdb30b5e848e20cec9d5225dedb3ac5601c9`. This curation changed neither its original caller nor its frozen data. The original caller/host build emitted **one MSB3277 assembly conflict warning**; the strict clean product/runner/launcher results do not erase that historical limitation.

The 17 rows comprise 12 struct member rows (two constructors, eight methods including getters, two properties) and five converter rows (one constructor and four overrides). Two type records additionally retain attributes, layout, ownership, interfaces and mappings. The canonical JSON SHA-256 is `80dd7b7b1c59a0fe093b0913aa2a3b9709a975fd5a7bdf09958bfd81f322b32e`; immutable scope SHA-256 is `9d17ad345f3935c59e48928166841b6f956310ace15ff64407f38779f3d7df45`. No owner exemptions apply. The unit enum and other virtualization types are outside this metadata scope.

## Actor and scope

Actual actor: `/workspace/scratch/virtualization-length-v284/actor`. PresentationFramework DLL SHA-256: `e66b4d00ce1d44dcd6b8f00306b0881aafe9bd52bfa050183d4a973c6bf6c8c8`; MVID: `1400a67b-dab6-4d38-90f3-e44b0342010b`. Paired PDB SHA-256: `07d14c18cfdb76f3f57c25c12b028c19cf9429bae2400b986bb3b91faafb0475`.

The actor composition includes uncommitted XAML dependencies. This establishes the actual new value/converter scope only; it is not clean-main, whole-WPF, all-TFM, Windows-runtime or package acceptance, and makes no complete virtualization control, item realization, scrolling, layout or rendering claim. Whole-collection coverage totals are context and are not an assembly-wide coverage acceptance. No repository-wide API inventory is refreshed here.

## Retention and verification

Raw acceptance, gate, metadata, helper-control, build and guard receipts are retained byte for byte or compressed without changing their uncompressed bytes. `inputs/scoped-sources.tar.gz` contains exactly the two scoped sources with deterministic archive metadata; `inputs/scoped-sources.sha256` compares their original bytes against live sources. Frozen rows, ordered IDs, provenance and the original inventory manifest are retained under `inputs/frozen-v264/`; the full immutable caller/runtime closure remains in `validation/VirtualizationCacheLengthParityV253/FrozenV264`.

The large, full unfiltered Cobertura is deliberately retained externally at **`/workspace/scratch/virtualization-length-v284/results/coverage.cobertura.xml`**, not copied into this compact bundle. Its SHA-256 is `050bad5c7ab2bc8be09e00f53e77d88cfedf4ee5a0588f8bd123ec70f209e4b2`, independently recorded in the raw gate and `evidence/uncompressed-originals.sha256`. This bundle alone cannot rerun the coverage gate without that external report and the actor DLL/PDB. Original runtime results, actor, fixtures, runner and launcher remain under `/workspace/scratch/virtualization-length-v284/`; build/extraction logs originate in `artifacts/virtualization-length-actual-v281` and `artifacts/virtualization-length-actual-v284`; helper reproduction remains `/workspace/scratch/virtualization-metadata-v264-preparation`.

From this directory, run `sha256sum -c SHA256SUMS` to verify retained files. From the repository root, run `sha256sum -c docs/validation/virtualization-cache-length-2026-10-17/inputs/scoped-sources.sha256` to verify live scoped sources. `evidence/uncompressed-originals.sha256` lists hashes and absolute original paths, including external coverage; paths in raw receipts describe this recorded run and are not portable paths. Reproduce in fresh external directories using the [actual harness instructions](../../../validation/VirtualizationCacheLengthActualV264/READY.md), [metadata helper](../../../validation/VirtualizationCacheLengthMetadataV264/README.md) and [parity preparation/provenance](../../../validation/VirtualizationCacheLengthParityV253/README.md). See the [consumer guide](../../virtualization-cache-length.md).

This documentation curation ran no builds, tests or validation harness and changed no product source, validation implementation or frozen oracle.
