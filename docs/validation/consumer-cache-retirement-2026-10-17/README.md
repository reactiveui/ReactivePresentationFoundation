# Ribbon consumer package-cache retirement V378 — 17 October 2026

At `2026-10-17T05:48:38.7964992Z`, the root-reviewed V378 helper retired only `/workspace/scratch/ribbon-consumer-v350-run02/packages` and `/workspace/scratch/ribbon-consumer-v350-run03/packages`. It removed 2,052 files totaling 368,894,618 logical bytes (352.0 MiB). The target directories are absent. Logical bytes are not a measurement of physically reclaimed storage.

Every retired file had an exact same-relative-path and SHA-256 keeper copy under `/workspace/scratch/ribbon-consumer-v350-run04/packages`; all 2,052 copy proofs passed. The 26 cached original package archives also matched their retained source archives. The complete run04 keeper remained present. The audit froze 8,761 initial entries. Full before/after guards preserved every entry outside the targets, including source, bin, publish, receipts, logs, feeds, original archives and other run siblings. The target absence and post-cleanup survivor checks passed.

## Execution and preserved evidence

The build completed with 0 warnings and 0 errors in 3.44 seconds. Audit, verify and execute each passed with exit code 0. The logs and matching `.exit` files are preserved in `evidence/`. The frozen inventory SHA-256 is `bee4106e56294ccc0bc64246d1daa75bec42ad72a591df7af2589fd1440fa4b3`; the helper PE SHA-256 is `52577b2745a7895939947f8b6ab6a50ee2fb9d4cbe50354481af7a539d00dd3e`; and the five-file source SHA-256 recorded at execution is `7699834223cba0871e37bcc9ef9e71f76a619d274455ff9baac7a2d6ed8c6a29`.

`evidence/inventory.json.gz`, `pre.json.gz`, and `post.json.gz` are deterministic compressed copies of the complete machine records; decompression preserves their original bytes. Their uncompressed SHA-256 values are, respectively, the inventory digest above, `4ffa5420d804ca9360a397d0501264b3640f0b2dac9269f34e43b78fc3d436be`, and `5e8381f370e993d2f3e80bf69b50572358f7e7a0020ad15e7ef8a5d61c7f62db`. `receipt.json`, `deletion-started.json`, and `root-review.txt` retain the completion receipt, durable start marker, and root's review and attestations. `evidence/source/` preserves the five source files as they were at execution, including the original helper README. Its original README SHA-256 was `74a9ac401df6d23bcd9121fea92983a09d5e502e0f30b0f66c7408c1972efcb3`.

The helper README in `validation/ConsumerCacheRetirementV378/` was updated after execution to record this outcome. The source identity in the receipt remains the original execution-time identity above; this later documentation edit does not replace or recalculate that identity. The archived source snapshot allows independent comparison against the source hash inputs.

Run `sha256sum -c SHA256SUMS` from this directory to check the durable bundle, including this README and the stored compressed-record bytes. The checksum file does not checksum itself.

## Replay boundary and limits

Direct replay using the retired run02/run03 cache paths is no longer available. The preserved original archives allow a separately prepared restore; they do not establish the same historical cache extraction or replay state. Run04 retains its complete `COMPLETE_28_CASE_PROFILE` and `IMMUTABLE_INPUTS_PASS` state, while overall `ProductAcceptance` remains `HOLD`. This cleanup does not establish native Windows, signature, or release acceptance.

The process scan inspected same-UID processes and recorded environment values by digest only. The exact UID-0 daemons PID 202/start 1197 and PID 253/start 1220 remain a limited exception: their cwd, executable, open descriptors and environment were not proven free of target references. The sequential process checks are not atomic and do not lock out new consumers. Memory-mapped use without an open descriptor, alternate namespaces or path aliases, and future use remain unproven. The cleanup therefore does not establish universal absence of references or consumers.
