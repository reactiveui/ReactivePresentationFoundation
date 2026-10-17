# Completed bounded execution retirement v237

On 17 October 2026 at 03:23 UTC, the reviewed helper completed freeze, verification and deletion for exactly **1,009 generated files totaling 1,462,253,677 logical bytes** under `artifacts/hourly-regression-v10/pinned`. Logical bytes are the sum of file lengths, not a measurement of physical disk space reclaimed. The exact historical v10 binary replay from these files is retired.

## Preserved scope and proof

The frozen before inventory pins the complete captured scope; the after inventory confirms all survivors remained unchanged. It recorded 2,902 entries before deletion and 1,652 after, a difference of exactly 1,250 target entries: 1,009 files and their containing directory entries. The inventories include full relative paths, entry types, logical lengths, and SHA-256 values. The target subtree totals 1,462,253,677 logical bytes.

The complete v11 pinned set remained present: 1,021 files, unchanged. The three retained v9 dependencies used by the isolated migration host also remained protected: `ReactiveUI.Primitives.dll`, `ReactiveUI.Primitives.Core.dll`, and `ReactiveUI.Disposables.dll` under `artifacts/hourly-regression-v9/pinned/RPF.WindowsBase.Tests/`. The remaining v10 siblings, all captured historical source, metadata, coverage and result records, and other inventoried survivors were unchanged.

The fresh [consumer review](records/consumer-review.txt) records the reviewed scope and consumer findings. The [deletion-start marker](records/deletion-started.json), [build output](records/build.txt), [freeze output](records/freeze.txt), [verification output](records/verify.txt), and [delete output](records/delete.txt) preserve the operation receipts. Verification and deletion each reported all guards passed, including retained siblings and v9/v11 checksums. The durable manifest checks completed 50 checks successfully.

The historical v11 report captured both v10 and v11 retained at that time. This new receipt supersedes that report only for the retention status of the exact `artifacts/hourly-regression-v10/pinned` subtree. The v11 retention statement remains valid, and the frozen historical report and its receipt are not edited. Earlier protections for v10 siblings, v9 dependencies, source, metadata, coverage, results and all other historical evidence remain in force.

This cleanup changes no product source or behavior and does not rerun historical tests. Exact binary replay from the retired v10 files is no longer available; retained source hashes and historical observations do not imply bitwise recreation.

## Durable records

- Complete immutable [before inventory](records/before.json.gz) and [after inventory](records/after.json.gz), compressed with gzip timestamp zero. Their uncompressed SHA-256 values are recorded below.
- [Final completion receipt](records/receipt.json), the readable machine receipt recording the completed deletion and its final counts and hashes.
- [Deletion-start marker](records/deletion-started.json), consumer review, and build/freeze/verification/deletion logs.
- [Bundle SHA-256 manifest](records.sha256), covering this README and each retained record.

| Original uncompressed inventory | SHA-256 |
| --- | --- |
| `before.json` | `ca8569c7f5c65ee84e3da8b8730f7b7544be08b35570bbd27ab1986f8128cdc6` |
| `after.json` | `47bb7a88346761e76c25cdef76147fe47a6341d04273cfe36d9023ce0cc554d2` |

From this directory, `sha256sum -c records.sha256` checks the bundle. Decompress the inventories to verify their original hashes and compare complete entry sets. The completed deletion sequence must not be rerun against its historical freeze.
