# Historical scratch runner retirement, 17 October 2026

The eight literal obsolete runner trees under `/workspace/scratch/writer-services-v245`, `v251`, `v255`, `v257`, `v269`, and `v271` are now absent. The original frozen inventory contained 1,134 files totaling 429,017,855 logical bytes. The recovery removed the remaining 292 files and 218 directories, totaling 113,194,042 logical bytes; the original execution had already removed the first 842 files in its frozen ordinal order. These byte totals are sums of file lengths and do not establish physical disk space reclaimed.

The original v284 execution started at `2026-10-17T04:16:20.796468Z` and failed at `2026-10-17T04:16:47.8531729Z` during process inspection of `/proc/448071/fd/19`. Its inventory SHA-256 is `7a53c2f893acf5e8a79203c2d786fdf91325a07b0f0ebd0a9a76cd519798a2d4`; its failure SHA-256 is `8e40196ad788bcfdda181942740294caf02b3bdd64f785464a7259c97d597430`. That execution has no success receipt and remains recorded as failed.

Recovery v296 is a separate, completed operation. Its reviewed DLL SHA-256 is `5a574c508835e029752a2afe70fa7fd0b530975da9d38f06d3f8fef0408bf6aa`. It verified the exact original 842-file missing prefix, the 292-file surviving suffix, and all 3,325 preserved files against their original SHA-256 values. It removed the remaining 292 files, then confirmed all eight candidate roots absent and every original preserved path, type, file length, and SHA-256 unchanged. Recovery completed at `2026-10-17T04:23:12.6771389Z`. Its strict build completed with zero warnings and zero errors in 4.50 seconds.

The preserved set includes the complete v11 pinned tree, the three required v9 ReactiveUI DLLs, v275, XML-markup and datagrid scopes, affected parents and siblings, actors, fixtures, launchers, results and receipts. The complete machine receipt records snapshot hashes and details in [recovery-receipt.json](records/recovery-receipt.json).

## Process inspection limit

Both executions explicitly exempted only the same two UID-0 platform daemons from cwd, executable-link, and open-descriptor inspection: PID 202/start ticks 1197 (`dockerd`) and PID 253/start ticks 1220 (`containerd`). Their four UID fields, start identities, and complete NUL-delimited command lines matched the pinned values before and after recovery. Their cwd, executable links, and descriptors were unreadable to the task UID and are **not proven free of retiring paths**. All other live processes remained subject to the full same-UID process guards. This exception is a stated limit, not proof of complete descriptor inspection.

These are source-only C# helper implementations and operational evidence. Their compilation and execution do not establish product behavior or product test coverage.

## Durable records

- [Original inventory](records/original-inventory.json.gz) is gzip-compressed with timestamp zero; its uncompressed bytes have SHA-256 `7a53c2f893acf5e8a79203c2d786fdf91325a07b0f0ebd0a9a76cd519798a2d4`.
- Original deletion-started marker, failure, final build log, recovery identity, strict build log, and final receipt are retained under `records/`.
- Complete recovery before/after inventories and candidate/preserved subsets are retained as `records/recovery-*.json.gz`; their uncompressed SHA-256 values bind directly to the final receipt.
- `SHA256SUMS` covers each record and this README. Run `sha256sum -c SHA256SUMS` from this directory to check the bundle. Decompress the inventory with `gzip -dc records/original-inventory.json.gz` to check its original byte-exact identity.
- The original helper and live operation artifacts remain in `artifacts/scratch-runner-retirement-v284/` and `artifacts/scratch-runner-recovery-v296/`; no original evidence was edited.
