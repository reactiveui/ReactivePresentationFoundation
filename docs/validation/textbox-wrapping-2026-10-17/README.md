# TextBox wrapping integration — 2026-10-17

The final frozen actor1642 accepts the bounded `TextBox.TextWrapping` contract and exercised portable editor behavior on Linux with actual .NET 10.0.13. Raw selected-member metadata matches official WPF 10.0.13; 26 focused tests and the genuine-reference caller pass. Consumer behavior is documented in [TextBox wrapping](../../textbox-wrapping.md); replay inputs are in the [public fixture](../../../validation/TextBoxWrappingParityV1645/README.md).

## Final receipts

| Gate | Retained result |
| --- | --- |
| Strict third framework closure build | 0 warnings, 0 errors; 46.58 seconds (`results/final-framework/framework-third.log`) |
| Raw selected-member metadata | Raw equality PASS; all 107 leaf mutations rejected (`results/wrapping/TextBox-final-comparison.json`) |
| Final focused execution | 26 passed, 0 failed, 0 skipped (`results/wrapping/third-final-actor-launcher`) |
| Complete changed-method coverage | 262/264 executable lines (99.24%), 155/158 branches (98.10%); 98% gate PASS (`results/wrapping/third-final-whole-method-coverage.json`) |
| Genuine-reference caller | Official WPF 10.0.13 reference compilation; candidate execution PASS (`results/wrapping/final-reference-caller-launcher`) |
| PDB/source identity | 1,112 source documents verified (`results/final-framework/pdb-review/identity-receipt.json`) |

Metadata acceptance is limited to the declared `TextWrappingProperty` field, `TextWrapping` property, and its accessors, including raw nullable encodings. Enclosing TextBox metadata is diagnostic. The caller tests default and all three values, shared TextBlock property identity, and invalid-enum rejection against the physical candidate closure. Linux replay does not establish Microsoft Windows WPF runtime behavior.

The authoritative C# scope review retains 31 complete TextBox ranges, eight TextBlock ranges, and the entire new TextBoxLineLayout and TextBoxVisualLine files. Initializers and source-derived branch fallback remain in the denominator. The audit records exact annotation-only transformation and unchanged other wrapping sources; it is a source-semantic comparison, not IL equivalence. Coverage retains two uncovered executable lines and three uncovered branches, including defensive and reentrant custom-measurer paths. No 100% coverage or full text-engine, native rendering, or IME fidelity is claimed.

## Retained history

The initial focused run passed 20 cases but failed the complete-scope coverage gate. Six supplemental cases expanded the same suite to 26; the second run passed against actor1627, and the final third run passed against actor1642. These are 26 unique tests, not the sum of runs. The initial raw metadata comparison failed on nullable dependency-property field encoding and remains retained alongside the final passing comparison.

## Evidence retention and verification

The source-only [evidence archive](evidence.tar.gz) and [outer SHA-256 manifest](SHA256SUMS) retain wrapping receipts under `results/wrapping`, final framework receipts under `results/final-framework`, prior and final frozen sources under `sources/prior` and `sources/final`, the public fixture and shared metadata/tool sources under `fixture`, and binary pins under `proof`. The authoritative C# scope source, project/configuration, outputs and build/run receipts are retained alongside the prior v1625 audit. No Python helper is a replay dependency.

Original locations `/tmp/textbox-wrap-v1628-results`, `/tmp/recovery-v1642-results`, and the frozen source directories are provenance rather than portable replay destinations. Binaries, PDBs, signing keys and raw profiling files are excluded. Verify `sha256sum -c SHA256SUMS` beside the archive, extract into an independent directory, and verify its inner `SHA256SUMS`. Local binary pins describe the tested physical closure and are not bundled replay binaries. The seal procedure is `/workspace/scratch/seal-wrap-v1653.sh`; its independent extraction also compares the accepted four production sources byte-for-byte.

Independent extraction verified every inner hash, actor\/runner\/tool\/runtime binary pin, and all four final production sources. No executable binary, PDB, signing key, raw profiling file or Python helper is present in the archive.
