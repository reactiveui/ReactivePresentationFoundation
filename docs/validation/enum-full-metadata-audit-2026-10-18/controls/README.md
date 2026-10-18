# Actual compiled-helper controls — v3523

Root built the retained [harness source](source/) in v3519, then ran v3523 against the actual final v3513 enum audit binary. The [build receipt](build/receipt.json) exited 0; the [run receipt](run/receipt.json) exited **0**, without timeout, in **8.327 seconds**. [Actual stdout](run/stdout.log) reports `verified: true`, **2 narrow baselines, 11 metadata mutants, 3 preflight exceptions** across 16 isolated worker processes. [Summary](summary.json) retains exact tool/harness/source-input hashes and all actual results. The harness source README describes preparation-time expectations; these receipts supply the actual execution status.

The harness invokes the actual compiled tool's manifest reader, actor validation, frozen metadata extraction, raw Constant extraction, difference walker and comparator through reflection. Each case gets a fresh process. The baselines compare real DispatcherPriority with itself and a generated fixture with an identical generated baseline. The eleven mutant cases use actual emitted PE metadata with changed hashes/manifests. No fixture is executed as managed code.

This is **one-target testing of actual compiled helpers**, not a second full 310-target batch acceptance run or genuine API parity for synthetic fixtures. The exact 310-target authority remains pinned while the harness deliberately bypasses the batch loop for extraction controls. A successful control means the expected acceptance or rejection occurred; the mutant result's `accepted: false` is expected rejection, not a failed harness test. The storage-code case specifically proves raw Constant rejection when the semantic comparator still reports equality.

| Control result | Category | Actual outcome |
| --- | --- | --- |
| [real-baseline](results/real-baseline/result.json) | narrow-baseline | Equal; accepted |
| [generated-baseline](results/generated-baseline/result.json) | narrow-baseline | Equal; accepted |
| [literal-value](results/literal-value/result.json) | metadata-difference | Rejected: `/contract/fields/1/constant`, `/literalStorage/1/value` |
| [storage-code](results/storage-code/result.json) | metadata-difference | Rejected: `/literalStorage/1/typeCode`, `/literalStorage/1/value` |
| [underlying-type](results/underlying-type/result.json) | metadata-difference | Rejected: `/contract/fields/3/type`, `/literalStorage/0/typeCode`, `/literalStorage/0/value`, `/literalStorage/1/typeCode`, `/literalStorage/1/value`, `/literalStorage/2/typeCode`, `/literalStorage/2/value` |
| [extra-field](results/extra-field/result.json) | metadata-difference | Rejected: `/contract/fields`, `/literalStorage` |
| [missing-field](results/missing-field/result.json) | metadata-difference | Rejected: `/contract/fields`, `/literalStorage` |
| [type-flags](results/type-flags/result.json) | metadata-difference | Rejected: `/contract/flags` |
| [field-flags](results/field-flags/result.json) | metadata-difference | Rejected: `/contract/fields/1/flags` |
| [type-attribute](results/type-attribute/result.json) | metadata-difference | Rejected: `/contract/attributes` |
| [private-flags](results/private-flags/result.json) | metadata-difference | Rejected: `/contract/fields/0/flags` |
| [private-attribute](results/private-attribute/result.json) | metadata-difference | Rejected: `/contract/fields/0/attributes` |
| [private-type](results/private-type/result.json) | metadata-difference | Rejected: `/contract/fields/0/type` |
| [reduced-core](results/reduced-core/result.json) | preflight-exception | `System.IO.InvalidDataException`: Exact retained 167-file official core authority required |
| [reference-authority](results/reference-authority/result.json) | preflight-exception | `System.IO.InvalidDataException`: Reference authority membership: Accessibility |
| [targets-authority](results/targets-authority/result.json) | preflight-exception | `System.IO.InvalidDataException`: Exact retained v3446 owner-qualified 310-target authority required |

The three preflight rows are structured expected `InvalidDataException` evidence, **not metadata-difference evidence**: recomputed CLI hashes do not authorize a reduced core closure, relocation of a genuine REF authority primary, or replacement of the 310 targets with one target. The actual exception types/messages and recomputed manifest hashes are retained in each linked result and raw error artifact. These controls do not establish unsupported-dependency rejection, physical-replacement race resistance, or every alternate assembly identity/key case.

[Raw text archive](raw-text-results.tar.gz) retains **149 files**, including all case descriptions, emitted-actor manifests, worker stdout/stderr, real extraction/Constant/comparison JSON, structured result JSON and preflight errors. [Raw text hashes](raw-text-SHA256SUMS) cover every archived file. Unpack with `tar -xzf raw-text-results.tar.gz`; paths are relative to `/tmp/enum-audit-controls-results-v3523`. Compression uses the same deterministic tar/gzip policy as the full audit archive.

**Fourteen DLL files are intentionally omitted**; their paths are listed in [omitted binaries](omitted-binaries.txt). These include generated baseline/mutant metadata fixtures and the copied genuine authority negative-control file. Fixture full identities/MVIDs do not imply valid original strong-name signatures or genuine product implementations. The harness source can recreate fixtures; retained raw source/result hashes identify what root actually used. This packet contains no DLLs and claims no fixture execution, strong-name validity, Windows behavior, new product coverage or full assembly completeness.
