# Windows bitmap capture: independently reviewed evidence

The uploaded Windows capture has passed archive, provenance, compiler-input, and corpus-structure review. It is evidence for the native `BitmapSizeOptions` oracle; it does **not** accept the RPF implementation or close the thirteen bitmap HOLD rows.

The [retained evidence capsule](validation/bitmap-windows-capture-2026-10-17/README.md) contains the original ZIP and supplied checksum, C# archive verifier, and independent review results. The ZIP SHA-256 is `983b7a3d305d2692108949c9475ae53d6024a2ef2f59dada60d0b4559e8f2203`.

## What was verified

- The ZIP contains one capture root, 51 file entries (50 manifest-guarded files plus the manifest itself), with 13,919,916 uncompressed bytes. The C# archive verifier checks paths, collisions, size limits, the supplied ZIP digest, and the capture's file manifest before extraction.
- The thirteen retained build inputs match raw repository bytes at commit `31ebb9a38d2808ad6df18bcfe4df8b3fb2863765`. The captured caller's PE metadata, portable PDB, CodeView identity, deterministic PDB checksum, and document SHA-256 values agree. The caller references native `PresentationCore` for `System.Windows.Media.Imaging.BitmapSizeOptions`.
- All 206 compiler reference hashes match independently obtained files from the exact recorded reference packs: 166 from `Microsoft.NETCore.App.Ref/10.0.12` and 40 from `Microsoft.WindowsDesktop.App.Ref/10.0.13`. The earlier result compared only the 40 desktop references; the complete result supersedes that limitation and both records are retained.
- The capture receipts report Windows `10.0.26300`, X64, and .NET `10.0.13`, with runtime roll-forward disabled. All eight recorded commands completed with exit code zero. All nine native output file hashes agree with the receipt.
- The main corpus has 304 rows in the expected culture and case order; the availability corpus has five expected factory rows. Review checks schema, duplicate properties, row identities and order, and the availability states. It does not compare the 304 native outcomes with RPF outcomes.
- The review baseline passed. Eight altered controls were rejected with their expected guard messages: runtime receipt, output bytes, source bytes, command timeout, rehashed row order, rehashed duplicate property, caller MVID, and PDB document bytes.

## Limits and next acceptance step

No captured DLL was loaded or executed during independent review. Retained runtime identities and receipts are internally consistent, but the runtime implementation binary closure was not retained. Compiler reference byte verification therefore does not establish byte verification of the runtime closure. The upload is locally supplied evidence, without remote attestation.

Product acceptance still requires replaying the same corpus against RPF, comparing complete results including exception details and reference identity, and satisfying the existing acceptance gates. Until that work is reviewed, the thirteen bitmap rows remain HOLD. The archive's own `CAPTURED_REVIEW_REQUIRED` receipt is a historical capture status, not an acceptance decision.

The [RPF implementation record](bitmap-size-options.md) now establishes exact declared API metadata, five exact availability cases, and the 304-row comparison with an explicit CoreLib newline projection. Raw comparison on the same Windows runtime remains the next proof for the historical behavior gate.
