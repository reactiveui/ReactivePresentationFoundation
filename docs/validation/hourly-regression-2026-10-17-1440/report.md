# Hourly regression — 2026-10-17 14:40 UTC

The first clean broad cycle after the rejected 13:24 UTC v988 overlap passed **2,886 / 2,886 existing Linux .NET 10.0.13 tests**, with both examples exiting 0. This cycle resolves the six previously reported failures; the overlapping v988 execution is not a clean pass. Each of the six suites and two examples executed once, without retries, from **14:40:13.200623716–14:40:51.906882424 UTC**.

| Entrypoint | Passed / total or output | Exit |
| --- | --- | --- |
| RPF.Core.Tests | 34 / 34 | 0 |
| RPF.WindowsBase.Tests | 716 / 716 | 0 |
| RPF.Presentation.Tests | 1,894 / 1,894 | 0 |
| RPF.Wpf.Skia.Tests | 176 / 176 | 0 |
| RPF.Rendering.Skia.Tests | 4 / 4 | 0 |
| RPF.Media.Tests | 62 / 62 | 0 |
| ValueSerializer.Direct | `12.5` | 0 |
| DateTimeSerialization | two identical `2026-10-16T12:34:56.1234567Z` lines | 0 |

Ten strict Release net10.0 builds completed with zero warnings and zero errors. The initial Skia environment setup encountered two dangling links into a retired cache. Its failed build log is retained; root repaired both bin links and resumed only the remaining builds before any test execution. This was an environment setup failure, not a product bug or a test retry. Original build/run scripts and all eleven build logs preserve that distinction.

The committed source base is `fd895c34d513f3ba19947f9cbd7fc19caa2a0bf4`, with exactly one recorded generated sample-package input, `samples/RPF.PackageVersion.props` (`preview.0.525`). The retained committed-source verifier uses `--no-filters` for all 2,544 committed files. `source-scope.txt`, `extra-inputs.txt`, the generated props and source/input manifests identify the scope without substituting unverified root foundation code. Before/after guards pass for 1,058 pinned runner hash entries, 2,103 input checks and the native checks. Producer-copy and Extensions dependency/hash checks are retained separately.

The frozen actor identity review passes for **ten modules and 1,064 source documents**. The complete `pdb-review-result.json` and `pdb-review/identity-receipt.json` retain DLL/PDB hashes, MVIDs, deterministic PDB checksums and per-document hashes. Only their audited source documents are retained, under `pdb-review/sources`; `logical-source-map.tsv` maps these files to original and frozen snapshot paths. This is a scoped source archive, not an unrelated repository snapshot. Supplementary `System.Windows.Extensions.dll` has dependency/hash checks but no matching PDB in this closure; it is **not** one of the ten PDB-proven modules. The source producer remains frozen; further binding builds wait until root retires its pins.

[The evidence capsule](evidence.tar.gz) contains original scripts, actual bounded launcher receipts and stdout/stderr, six TRX and six TUnit results, exact `times.tsv`, all build logs, source/input/native/pinned manifests and check outputs, full PDB identity reports, audited source documents and the source of both review tools. It contains no DLLs, PDBs or symlinks. `inner.sha256` authenticates every retained evidence file; [records.sha256](records.sha256) authenticates the capsule and this report. A fresh extraction independently passed every inner checksum and the per-document source hash/length mapping. Original absolute paths in receipts identify historical locations and are not instructions to rerun commands.

This existing-suite result does not establish executed Windows WPF equivalence, Windows runtime acceptance, native UI parity, package acceptance, global coverage or whole-framework parity. The six recent focused compatibility cohorts retain their independent metadata, caller and selected coverage boundaries. Documentation preparation ran no build, test, example, Git operation or product source change. The next unchanged broad cycle must start **no earlier than 2026-10-17 15:41 UTC**.
