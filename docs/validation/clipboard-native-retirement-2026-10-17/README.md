# Clipboard native staging retirement — 17 October 2026

At 2026-10-17 05:10:07.739107 UTC, the V344 helper retired only `/workspace/scratch/clipboard-csv-v222-final/native-build`: 85 duplicate files totaling 618,239,372 logical bytes (589.6 MiB). The target directory was absent afterward. This is a logical byte count; physically reclaimed storage was not measured.

The cleanup was limited to redundant native build staging. Before deletion, each of the 85 files matched the accepted runner file at the same relative path and digest. All 307 accepted runtime files remained at their original paths and bytes (81 actor, 224 runner, 2 fixture). The complete before/after survivor inventories also match for every other guarded path, including the remaining CSV source, receipts, results, and evidence. No historical machine receipt or archive was modified; this bundle contains copies of selected records.

## Evidence and verification

`evidence/build.log`, `audit.log`, `verify.log`, and `execute.log` preserve the actual command results. Build succeeded with 0 warnings and 0 errors in 5.60 seconds. Audit froze the inventory without deletion; verify passed the exact-target, accepted-runtime, and duplicate-copy guards; execute completed and verified the survivor inventory. The frozen inventory SHA-256 is `2d3c4ce7ac450e7220fa7f382cadfdb07a355c5c9f5b76a8eb337ae9f981b3e0`. The receipt records the compiled helper SHA-256 as `e2f7d06fdb473014b87a0f4395d17ca3ef2f084d7072a2bade3a40dcc10cf3ce` and the retired target manifest SHA-256 as `57d83d3514f8150e10fd31f591aa5218f4c1de391baf72b309315b43875c2030`.

`evidence/inventory.json.gz`, `pre.json.gz`, and `post.json.gz` are gzip-compressed copies of the full machine records. They were decompressed and byte-compared with the originals during bundling. Their uncompressed SHA-256 values are, respectively, the inventory digest above, `ff240b26eb6cba0d5c0078f47fb73a283dbbe82ee7f3b51d47f887a4262f3fff`, and `f542136965f0751a5f90067bfd21dd73e20e1ae8f3e008e68e5af254b8f210f7`. `evidence/receipt.json`, `deletion-started.json`, and `root-review.txt` preserve the completion receipt, execution marker, and reviewed consumer/replay assessment. The original V344 helper source and target manifest are retained under `evidence/source/`; the original temporary executable is identified by its digest in the receipt and was not copied into this bundle.

From this directory, `sha256sum -c SHA256SUMS` checks every bundled file except `SHA256SUMS` itself. The sums cover the README and compressed archive bytes as stored.

## Replay boundary and limits

The accepted launcher runs native children from the retained runner, and native-build was not an accepted runtime root. Replaying from the accepted runner retains its original runtime closure. Direct execution from the retired staging path is no longer available; running the historical build recipe again would recreate it. This cleanup does not establish replay against a changed global source tree, reproduce Xorg `:122`, or demonstrate genuine Windows Clipboard parity.

The process guard inspected other live processes for UID, start time, command, cwd, executable, and open file descriptors. Two exact UID-0 daemons remain an explicit visibility exception: PID 202/start 1197 and PID 253/start 1220. Their cwd, executable, and descriptors could not be proven free of the target. The sequential `/proc` snapshots are not an atomic system-wide snapshot or a lock against new consumers; the guard also does not establish absence of memory-mapped use without an open descriptor, namespace use, or future consumers. These limits are recorded in the receipt and root review.
