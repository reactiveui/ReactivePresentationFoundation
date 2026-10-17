# Clipboard native staging retirement V344 — completed

On 17 October 2026 at 05:10:07.739107 UTC, the V344 helper retired only `/workspace/scratch/clipboard-csv-v222-final/native-build`: 85 files and 618,239,372 logical bytes. The target directory is absent. This count does not establish physical storage reclaimed.

The built helper passed the audit, verify, and execute stages. The audit froze the target and survivor inventories; verify confirmed that all 85 target files matched accepted runner copies and all 307 accepted runtime files retained their accepted bytes; execute deleted the exact target and verified the complete post-cleanup survivor inventory. Build completed in 5.60 seconds with 0 warnings and 0 errors. The operational logs and full compressed machine inventories are retained in [the durable retirement receipt](../../docs/validation/clipboard-native-retirement-2026-10-17/README.md).

The accepted actor (81 files), runner (224 files), fixture (2 files), original paths and bytes, all other final-root siblings, and scoped CSV source, receipt, result, and evidence files survived unchanged. Direct execution from `native-build` is retired; the historical build recipe could recreate this redundant staging directory. The accepted launcher runs native children from runner.

The receipt records the frozen inventory SHA-256 `2d3c4ce7ac450e7220fa7f382cadfdb07a355c5c9f5b76a8eb337ae9f981b3e0`, compiled helper SHA-256 `e2f7d06fdb473014b87a0f4395d17ca3ef2f084d7072a2bade3a40dcc10cf3ce`, and target manifest SHA-256 `57d83d3514f8150e10fd31f591aa5218f4c1de391baf72b309315b43875c2030`. The source snapshot, manifest, root review, receipt, deletion marker, and build/audit/verify/execute logs are preserved in the durable receipt bundle. The original temporary compiled helper remains identified by hash, not archived.

## Scope limits

The cleanup does not establish accepted replay against a changed global source tree, reproduce Xorg `:122`, or demonstrate genuine Windows Clipboard parity. Historical source and machine evidence were preserved unchanged. Process snapshots are sequential, not an atomic global snapshot or a lock against new consumers. Exact UID-0 daemons PID 202/start 1197 and PID 253/start 1220 remain the documented exception: their cwd, executable, and descriptors were not proven free of the target. Memory-mapped use without open descriptors, namespaces, and future consumers are also outside the guard's proof. The receipt and reviewed root assessment document these boundaries.
