# Independent dictionary parent-label delta review v2747

PASS — zero blockers. The final archive corrects the external-parent signing description, with exactly the intended four changed files and no product, evidence-result, public-packet or documentation-content delta.

Final archive: `/tmp/character-metrics-dictionary-sealed-v2743/evidence.tar.gz`, 2,592,678 bytes, SHA-256 `660b0dcdf46a9bcc3383b6cf8c4b7e5dde449392e2d8e1d521152620ef292b69`.

This fresh independent review inspected member names/types before extracting into `/tmp/dictionary-parent-label-review-v2747/extracted`. Only ordinary shell inspection and private review output were used; no managed execution, build, test, authored-script execution, syntax check, Git operation or live repository write occurred.

## Independently verified inventory and origins

- 1,444 regular files and 75 directories; zero unsafe paths, links, special-file entries or duplicate member names.
- Complete file set equals both the previous archive inventory and the 1,443-entry payload hash manifest plus the manifest itself. All 1,443 payload hashes pass.
- All 1,437 three-column INPUTS.tsv origin rows are well formed; every physical origin hash and byte comparison with the extracted destination passes.
- All 43 omitted binary-origin hashes pass. All four external verification-tool hashes and the public-build-key hash pass.
- Exactly 1,440 payload files are byte-identical to the independently reviewed v2731 extraction. Only PARENT.txt, tools/sealer.sh, INPUTS.tsv and PAYLOAD-SHA256SUMS differ.

## Exact delta

PARENT.txt retains the identical root-supplied parent `77ea795aa73485067fd0ff66167a7d48924b8e7d` and actor/source-head disclaimer. Its first two lines now say “Root-supplied main parent” and explicitly disclaim Git signature verification, applying the unsigned signing policy to the subsequent root-authored commit rather than the external parent. This review makes no assertion about the external parent's actual signature status.

The sole tools/sealer.sh source delta is the corresponding printf text. No execution, collection, validation or retention logic changes. The existing ROOT_UNSIGNED_PARENT variable name is unchanged; the emitted claim is corrected.

INPUTS.tsv changes only the sealer source hash and the physical actor-now.log origin from the v2728 sealing directory to the v2743 sealing directory; actor-now.log content/hash is identical. PAYLOAD-SHA256SUMS changes only its three entries for INPUTS.tsv, PARENT.txt and tools/sealer.sh. The previous archive's historical sealer-origin hash is expected no longer to match the intentionally edited physical sealer; every new origin passes.

## Carry-forward scope and completion

Preserve `/tmp/dictionary-archive-review-v2731/REVIEW.md` as the historical full independent review of archive v2728 (SHA-256 `826e391e5a9aa893d2d7adcfb7f73c47d252820bec49955cd56ffd90d9682256`). This delta review supersedes that report's “unsigned parent” wording and carries its unchanged semantic conclusions to final archive v2743 by complete file-set equality and 1,440 byte-identical files. The previous archive remains historical; final closure should identify v2743 only as the final archive.

The unchanged scope includes 1,163 retained PDB source rows, two product files and fourteen resource files, 112 canonical resource values, twelve final test methods/224 assertion sites, equal genuine/candidate contracts, retained 703 leaf/351 cardinality mutations, retained 13/13 plain, 12/12 covered and 1/1 restored results, 226/226 executable lines and 136/136 branches, 160 genuine-SDK caller checks against the frozen actor closure, fifteen negative guard cases, and the distinct later current-main build/test receipts. Those are preserved prior-review conclusions and retained root results, not newly executed runtime tests.

All four archived public documents and all 59 public-packet files are unchanged. Archived seal/extraction-pending prose remains a truthful pre-closure snapshot. Root may now write subsequent public completion records with this final archive hash and both the historical full review and this passing delta review. Windows behavior, other targets, installed-package use, font ownership/engines and full WPF parity remain unclaimed.

Readiness: PASS for final dictionary-section closure using archive v2743; zero blocking findings.
