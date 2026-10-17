# Template metadata attributes evidence — 2026-10-17

The [harness record](../../../validation/TemplateAttributesParityV924/README.md) explains results and scope. `current/` records frozen actor966; `historical/` records rejected or superseded actor950 evidence. No product binaries are included.

| Current artifact | Contents |
| --- | --- |
| `full-metadata.tar.xz` | Genuine 10.0.13/product JSON and comparisons for three types; raw exact, 181 rejected leaf mutations each |
| `runtime-coverage.tar.xz` | Bounded launcher receipt/output, TUnit report, raw Cobertura XML, 12/12-line coverage receipt and gate log |
| `strict-builds.tar.xz` | Strict .NET 8/9/10/11 build logs, zero warnings/errors |
| `identity-controls-and-tools.tar.xz` | PDB review/process launcher source and three negative-control receipts/output |
| `harness-source.tar.xz` | Focused caller/test, local metadata diagnostic and full metadata reader/comparator source |
| `records/` | Frozen actor hashes, post-focused verification, six-module/1,001-document PDB review and identity receipt |
| `source/` | Three exact producer source files and coverage configuration |
| `SHA256SUMS` | SHA-256 digests for current archives, sources and identity records |

Extract with `tar -xJf <archive>`; check digests with `sha256sum -c SHA256SUMS` from `current/`. Original absolute paths in receipts document provenance. Reproduction requires the recorded product/reference binaries and toolchain, intentionally omitted from this capsule.

Three upstream SDK commits were merged after producer creation. This establishes the recorded source/actor contract, not exact current-HEAD or broader repository acceptance, and makes no native Windows template-engine claim.
