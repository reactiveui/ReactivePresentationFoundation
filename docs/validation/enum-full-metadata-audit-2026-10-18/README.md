# Full enum metadata audit — 2026-10-18

Root's actual v3514 bounded run completed 930 metadata extractions with **zero extraction errors**, then 620 exact candidate-to-authority comparisons across the 310 owner-qualified public top-level enums. It exited **1**, retaining 42 differences: **REF 284 equal / 26 different; runtime 294 equal / 16 different**. This is a completed audit with remaining differences, not an all-pass result.

Every different row has exactly one changed JSON path: 26 at `/contract/attributes` and 16 at `/contract/flags`. There are **no observed differences in declared field sets, literal names/values/types/flags/attributes, `value__` underlying type, or raw Constant storage type-code/blob bytes** in these 620 comparisons. These statements describe the retained metadata extraction/comparison scope, not executable or Windows behavior.

## Scope and authority

The denominator is exactly the [four pinned manifests](inputs/) inherited from the [compiled presence inventory](../enum-compiled-baseline-2026-10-18/README.md): 310 owner/name pairs, 17 supplied candidate owners and two explicitly absent owners (PresentationUI and System.Windows.Presentation, both with zero selected enum targets). The additional 31 genuine owners / 442 public top-level enum definitions remain outside scope. The five physical ScrollGlyph definitions remain separate, each in its own owner. No wrong-owner/duplicate observation from the presence inventory is normalized away.

Candidate DLLs are the reviewed **mixed v3446 set**, including SDK graph outputs, older Ribbon output, UIAutomationTypes interface-build output and ten owner package payloads. This is not a fresh unified current-HEAD build. The exact physical paths and SHA256 hashes are retained in the manifests and `summary.json`; no DLLs are copied into this packet. A subsequent source fix does not change this immutable baseline.

REF authority is genuine Windows Desktop Ref 10.0.13 plus the exact 167-file core reference closure; all 50 desktop reference owners are retained for resolution, with only 17 selected owners compared. The runtime actor uses 17 genuine win-x64 implementation owner files and the same 167-file core reference closure. It is a metadata actor, not Windows execution. Official runtime package verification and adversarial control status are recorded below separately from the completed comparison counts.

## All 42 differences

[Difference inventory](differences.md) lists every failing owner/name/authority row and the exact changed path/value. [Raw differences JSON](differences.json) and [full summary](summary.json) retain exact attribute constructors/arguments, including every GUID and the complete forwarded-from assembly string.

- **25 REF COM rows:** UIAutomationTypes (21), UIAutomationProvider NavigateDirection (1), ReachFramework (3). Candidate attributes match the corresponding genuine runtime declarations; genuine REF differs. These are inherent REF-versus-runtime metadata conflicts for the pinned authority, not 25 missing declarations or inferred runtime failures.
- **1 additional REF row:** WindowsBase `System.Windows.Media.TextFormattingMode` has candidate/runtime `TypeForwardedFromAttribute` absent in REF. Its string names PresentationCore and the complete retained public key.
- **14 runtime Printing rows:** genuine runtime has `BeforeFieldInit`; candidate and REF lack it. These flags remain explicit failures; there is no normalization or subtraction.
- **2 additional runtime rows:** candidate `TabletHardwareCapabilities` (PresentationCore) and `JournalOwnership` (PresentationFramework) lack genuine runtime `Serializable`. Their REF comparisons pass. Any proposed source correction and fresh-candidate validation remain separate work.

Thus the same candidate cannot equal both pinned REF and runtime metadata for these differing authority declarations. No attribute removal, mismatch allowlist, normalized pass total, or overall platform completion percentage is claimed.

## Retained evidence and reproduction

- [Actual run receipt](run/receipt.json) and logs: exit 1, no timeout, zero extraction errors. Original execution locations remain unchanged in copied receipts.
- [Actual tool build receipt](tool-build/receipt.json) and logs: v3513 build exited 0. The tool originated in v3497, was hardened in v3502, then root corrected `CreateContext` to pass the pinned System.Runtime **full assembly identity** for the v3513 build. Final [source](tool-source/) is retained; its historical README/preparation hashes describe preparation, not final build attestation. [Current authority hashes](authority-sha256.txt) identify the final tool binary and final source. No binary is retained here.
- [Full raw archive](raw-results.tar.gz): all **2,481** original files (930 contract JSONs, 930 raw Constant JSONs, 620 comparison JSONs, one summary), **5,418,944 content bytes** (approximately 12 MiB allocated on the original filesystem). `tar -xzf raw-results.tar.gz` restores paths relative to the original results root. [Raw SHA256 inventory](raw-SHA256SUMS) hashes every uncompressed file. The GNU tar uses sorted names, epoch mtime, numeric uid/gid 0 and fixed permission policy; gzip omits timestamp/name. Nothing is omitted from the successful run.
- [Pinned authority manifest](tool-source/authority/genuine-reference.tsv), the four input manifests, [upstream license](authority/LICENSE), official runtime nuspec and source-preparation provenance are retained. Authority paths are historical; this packet does not redistribute the genuine DLLs.
- [Packet hashes](SHA256SUMS) cover all retained files except the hash list itself.

The first v3511 attempt failed during MetadataLoadContext bootstrap: a simple System.Runtime core name generated a version-zero/null-token request rejected by the immutable resolver. It exited 2 with **930 extraction errors**, zero completed comparisons and no usable equality result. Its [receipt, compressed summary and example error](failed-bootstrap/) are retained as failed evidence. It is not counted among the 930 successful extractions or substituted for v3514 results. Root fixed the core identity and rebuilt before v3514.

## Separate verification status

Official-runtime package preflight: root reported all 17 runtime manifest primary files verified against exact entries of the hash-pinned 10.0.13 official package. The original stdout was not persisted; root captured a subsequent [preflight stdout](authority/runtime-package-preflight-stdout.txt) at `/workspace/scratch/enum-runtime-authority-check-v3520.txt`. Package SHA256 is `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2`. The retained `authority/verify-runtime-inputs.sh` is source, not by itself an execution receipt. This separate read-only package check does not add comparison results.

The [actual compiled-helper controls](controls/README.md), prepared in v3510 and built in v3519, **passed in root's v3523 run**: exit 0, no timeout, 8.327 seconds, 16 isolated workers comprising two narrow baselines, eleven actual PE metadata mutants and three structured expected preflight exceptions. Every case links its actual result JSON; source, receipts and compressed raw text are retained without DLL fixtures. These are one-target actual-helper controls, not an additional full 310-target batch or a claim of every identity/dependency/race control. Preflight exceptions are rejection evidence, not metadata-difference evidence. The completed 620-comparison audit above remains the separate full-batch result.

This packet adds documentation/evidence only. It does not certify native backends, execute genuine Windows DLLs, establish runtime-binding behavior, measure executable coverage, or certify all WPF metadata. Enum executable line/branch coverage is N/A where executable denominators are zero.
