# Completed execution retirement v311

On 17 October 2026, the reviewed helper removed exactly 1,021 files totaling 1,463,208,790 logical bytes from `artifacts/hourly-regression-v11/pinned`. The exact historical v11 binary replay from this subtree is retired. Logical bytes are file-length totals and do not establish physical disk space reclaimed.

The frozen inventory SHA-256 is `6edd1fd0554d54dead81c8cc633f068dfc9949ffa209251e422a579bbbb1596d`. Verification passed before execution. The final survivor inventory SHA-256 is `79520655e70d57cf4885b9c62e38c7691b0ca9bbc8679f3e76bf34dc6be3ea1f`. The receipt confirms only the exact v11 pinned subtree was removed; the complete v12 set, three required v9 DLLs, accepted actors and Frozen data, and all historical v11 raw logs, results and receipts remain unchanged. The strict helper build completed with zero warnings and zero errors in 6.54 seconds.

## Process inspection limit

Only two UID-0 platform daemons were exempted from cwd, executable-link and open-descriptor inspection: PID 202 (`dockerd`) and PID 253 (`containerd`). Their pinned UID tuple, start ticks and exact command lines were checked. Their cwd, executable links and descriptors were unreadable to the task UID and are **not proven free of retiring paths**. Other live processes remained subject to full inspection. The process scan is a point-in-time check, not a lock against new consumers.

## Durable records

- `records/before.json.gz` and `records/after.json.gz` contain byte-exact compressed frozen and survivor inventories. Their uncompressed SHA-256 values are `6edd1fd0554d54dead81c8cc633f068dfc9949ffa209251e422a579bbbb1596d` and `79520655e70d57cf4885b9c62e38c7691b0ca9bbc8679f3e76bf34dc6be3ea1f` respectively.
- The machine receipt, deletion-start marker, root review, strict build, final audit, verification and execution logs are retained in `records/`.
- `SHA256SUMS` covers this README and every record. Run `sha256sum -c SHA256SUMS` here; decompress both inventories to check their original hashes.

The first audit rejected an evidence directory inside the repository before deletion began. Its original diagnostic is retained in `records/audit-rejected-location.log`; the corrected external audit, verification and execution passed.

This retirement supersedes the v11 pinned-retention statement in the historical [v11 report](../hourly-regression-2026-10-17-0313/report.md). The replacement [v12 report](../hourly-regression-2026-10-17-0432/report.md) records the current retained baseline. Both reports now link to this retirement. Original machine receipts, runtime logs and result archives remain unchanged.
