# Documentation archive integrity verification

The documentation followup copied original receipts and source bytes, packaged them, and performed checksum/archive/inventory checks. It ran no build, product test, genuine runtime capture or actual replay. Acceptance results remain those of the original root run.

`archives/complete-frozen.tar.gz` was created directly with `tar -czf … -C /workspace/scratch/manipulator-v384 frozen`, **with no exclusions or filtered input list**. No bin/obj or runtime pattern was excluded. This preserves every original Frozen path, including generated documents and runtime closure. The source capsule's bin/obj policy does not apply to Frozen.

| Integrity check | Result |
|---|---|
| Original Frozen manifest SHA256 | `9cf5dea157f6a649e1835136617a8da1f8490943e9385a01fab1662f418733e5`, exact final source pin |
| Original Frozen manifest content check from its correct directory | PASS, all 181 listed files |
| Independent complete archive extraction | `/workspace/scratch/manipulator-doc-archive-verify-p88MOQ/frozen` |
| Extracted full path inventory versus original full path inventory | Byte-identical sorted inventory: 208 entries, 182 regular files and 26 directories |
| Complete archive comparison against original tree (`tar -df`) | PASS, no differences |
| Extracted Frozen manifest SHA256 | Same pinned `9cf5dea…733e5` |
| Extracted original manifest content checks | PASS, all 181 listed files; 182nd file is the manifest itself |
| Total Frozen regular-file bytes | 122,077,391 |
| Original whole source-guard check before README edits | PASS, all 1,198 files matched original run manifest |
| Extracted source capsule versus original run source hashes | PASS, all 1,198 source/root/harness files |
| Source capsule complete member inventory | PASS, exactly 1,243 files, identical to retained sorted source list |
| Three extracted original harness READMEs versus saved original README copies | PASS, byte-identical |

The source capsule includes every file from the original actual source guard, plus metadata/genuine preparations, cohort guidance/license/provenance, and the relevant ECMA signing/build inputs. Its [source manifest](../inputs/source-capsule-SHA256SUMS) records each of its 1,243 file hashes. The original [absolute-path guard](../inputs/source-guard-at-validation.sha256) is preserved unchanged; relocation was used only for the independent extracted-byte verification.

All five archive member lists are retained under `inputs/`; top-level `SHA256SUMS` authenticates all retained documentation, receipts, inventories and compressed archives. Original raw JSON, XML, text and binaries inside archives were not rewritten. The only repository harness modifications were the three README leading status blocks, after their original bytes and complete original source closure had been archived.
