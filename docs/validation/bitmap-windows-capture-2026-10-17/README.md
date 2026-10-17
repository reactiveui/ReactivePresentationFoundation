# Native Windows bitmap capture evidence — 2026-10-17

Scope and limits: [Windows bitmap capture review](../../windows-bitmap-capture.md). This capsule preserves the original upload; extracted copies of its contents are intentionally omitted.

| Location | Evidence |
| --- | --- |
| `upload/*.zip` | Original supplied archive, retained byte for byte; includes captured executables as inert evidence |
| `upload/*.sha256.txt` | Original supplied ZIP checksum |
| `archive-verifier/` | C# archive-check source, project, successful build log and verification JSON |
| `review/build.log` | Metadata-review verifier build, zero warnings and errors |
| `review/review.json` | Initial successful review with only 40 independently compared compiler references |
| `review/review-all-compiler-inputs.json` | Complete successful review: all 206 exact-pack compiler references independently compared |
| `review/*.stderr` | Retained stderr streams for these review runs |
| `review/controls.log` | Baseline success and six expected negative-control failures |
| `review/controls-guarded-fixed.log`, `review/controls/` | Baseline plus eight guard-checked rejections, raw stdout/stderr, invocations, and altered input files |
| `SHA256SUMS` | Capsule file SHA-256 manifest, excluding itself |

The review implementation is [BitmapWindowsReviewV830](../../../validation/BitmapWindowsReviewV830/Program.cs), with [receipt checks](../../../validation/BitmapWindowsReviewV830/ReceiptChecks.cs) and [negative controls](../../../validation/BitmapWindowsReviewV830/Controls.cs). The archive checker is separate and never executes archive contents. Neither review executes the captured caller.

The archive verifier source preserves its historical fixed JSON-output path under `/tmp/bitmap-windows-review-v828`; adjust that output path when reproducing elsewhere, or consume its stdout. The archive check was invoked with the original ZIP, original checksum text and a new extraction destination. Its result records the original absolute upload and extraction paths; those paths identify the historical review and are not prerequisites for reading this capsule. After safely extracting the retained ZIP, metadata review takes `capture-root repository-root [canonical-reference-root]`. Complete compiler verification requires the exact recorded reference packs under the canonical root and the recorded commit available in repository history. Controls launch only the trusted locally built metadata verifier against isolated altered copies.

The main review reports `PROVENANCE_AND_CORPUS_STRUCTURE_VERIFIED`. That status is bounded to provenance and corpus structure; thirteen bitmap HOLD rows remain pending product acceptance. Runtime implementation binaries and a remote execution attestation are not part of this capsule.
