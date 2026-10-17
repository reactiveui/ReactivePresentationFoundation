# Clipboard CSV validation — 17 October 2026

This bounded receipt retains the CSV contract evidence for the four source files listed in `inputs/scoped-sources.sha256`. The [consumer guide](../../clipboard-csv-contracts.md) describes behavior and the breaking numeric migration from old RPF `Xaml = 4` to canonical `CommaSeparatedValue = 4`, `Xaml = 5`.

## Results and limits

- `evidence/run1-stdout.txt`: one unfiltered TUnit test passed in 19.662 seconds on real Xorg display `:122`, exercising the Rust backend's text-format recognition and independent native writer/reader actors.
- `evidence/run1-audit.json.gz`, its native-write/native-read companions, `run1-manifest.json.gz`, and `run1-restoration.json.gz`: retained actor/path/MVID/native provenance and restoration evidence. These receipts describe their frozen execution composition.
- `evidence/changed-spans.json`: 13/13 selected executable lines and 17/17 branches covered (100%). Individual receipts record DataFormats 1/1 line and no executable branches (N/A), Clipboard 10/10 lines and 7/7 branches, and RustClipboardBackend 2/2 lines and 10/10 branches. The enum declaration has no executable coverage denominator. `coverage.cobertura.xml.gz` is the original coverage report; its whole-assembly rates are distinct from these selected-span rates.
- `evidence/actual-v224/field-enum-metadata.json`: passing PE metadata check for the actual PresentationCore actor (`8b1698ad658756649c28708888e7aa2733a167aa1c81e461e87d61ec60c6520c`), including the static readonly CSV field and canonical enum values. The separate composed enum check in `artifacts/enum-csv-composed-v220` records strict comparison for all 109 enum types and paired-PDB proof for that actor; it is not included in this bounded bundle.

The original v214 experiment's 71 genuine Windows Clipboard calls were all blocked on Linux by `BadImageFormatException`. The retained v214 inputs are historical reference inputs, not successful Windows operational evidence. Source/RPF native tests do not establish genuine WPF Clipboard parity. Broader `autoConvert` and copy/persistence semantics and full 19-package consumer results remain pending. Intermediate build logs retained here may contain failed attempts and are not independent success claims.

## Retained bytes and verification

`inputs/retained-origins.json` maps retained files to original paths and SHA-256 digests of their uncompressed bytes. Gzip preserves those original bytes. `inputs/scoped-sources.tar.gz` retains the four scoped source files; its extracted bytes were compared with the source files and their SHA-256 list when this receipt was completed. The original coverage bytes were also checked against the retained origin digest and coverage-gate report digest. No tests were rerun to prepare this documentation.

`SHA256SUMS` covers every file in this bundle except itself, including compressed files as stored. From this directory, run `sha256sum -c SHA256SUMS` to check those retained bytes. Logs may be ignored by repository rules; include them explicitly when staging this directory.

The historical whole-source manifest predates later unrelated PresentationFramework enum changes. Preserve its original pins; it does not assert equality with the current global source tree. The scoped four-file source receipt and archive define the CSV source boundary. Native artifacts are identified by `inputs/native-manifest.json`; this bundle does not redistribute the executed binaries or native libraries and is an evidence receipt, not a self-contained replay kit.

The redundant `native-build` staging copy used during the retained native validation was retired on 17 October 2026. The accepted actor, runner, fixture, and historical CSV source/evidence archives remain preserved; the separate [retirement receipt](../clipboard-native-retirement-2026-10-17/README.md) records the exact deletion scope, survivor hashes, replay boundary, and process-inspection limits. `SHA256SUMS` has been refreshed for this note; the retained historical evidence bytes are unchanged.
