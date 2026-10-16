# CultureInfoIetfLanguageTagConverter validation

This directory retains the scoped 2026-10-16 evidence for `System.Windows.CultureInfoIetfLanguageTagConverter`. The behavior guide is [docs/culture-info-ietf-language-tag-converter.md](../../docs/culture-info-ietf-language-tag-converter.md).

## Root v12 result

The independent root review is [artifacts/root-culture-ietf-review-v12.log](../../artifacts/root-culture-ietf-review-v12.log), with raw observations in `records/root-v12-*`. Worker evidence (`worker-v12-corrected-*`) is separate from the root result.

| Check | Retained result |
| --- | --- |
| Plain actual-actor tests | 7 passed, 0 failed, 0 skipped; `root-v12-plain.txt` |
| Collector actual-actor tests | 7 passed, 0 failed, 0 skipped; `root-v12-coverage.txt` |
| Whole converter source | 14/14 executable lines and 10/10 branches, both 100%; `root-v12-coverage-receipt.json` |
| Canonical metadata | Full public/protected declarations match canonical WPF 10.0.13; `root-v12-metadata-comparison.json` |
| Identity and restoration | Prelaunch original/copy identity, runtime binding, and post-run restoration retained in `root-v12-{plain,coverage}-{before,runtime,after}.json` |

Coverage comes from one unfiltered actual-DLL report, `records/root-v12-coverage.cobertura.xml.gz`, without module, source, or member collection filters or merged reports. The shared changed-code gate selects the entire converter source file from that report (`ranges: null`). The collector's total actor percentage is not the changed-file percentage. Metadata comparison includes flags, parameter names, nullable annotations, and constructor-aware attribute identity, including the distinction between `Type` and string constructor arguments.

The tested frozen actor is `artifacts/input-culture-converters-composed-v12/actor/PresentationCore.dll`, SHA-256 `506b7de812f906eb73e9fab6a28e529967b2995f552f38368bb1e7901285ac24`, MVID `be56d772-34ac-4d24-aa30-47d6de0695a5`. Converter source SHA-256 is `80b128606c4496d9e793bdbe2e5803321b0f10bf00a2a02a676ef090d5d543aa`. Canonical caller DLL SHA-256 is `f9952a6e7f86c829d3917bdf0c7e25ae3cd539ad37ea54ec7ef78cdc03e1d9e3`; caller source SHA-256 is `a9554e8affc14600dfa52c7822aa52a571ed86211b0b13335390701bddc782b1`. See `frozen-source.sha256` and `frozen-caller.sha256` for exact source, project, DLL, and PDB hashes.

`RunEvidence` compares frozen actor/caller originals and execution copies before launch, pins SHA-256, MVID, and paths in a manifest supplied to the child, and verifies runtime loaded paths and MVIDs. Collector execution permits instrumentation of the execution copies; it verifies frozen originals and exact restoration of the recorded files afterward. It does not require pristine runner hashes while instrumentation is active. Both root after-records report successful restoration.

## Behavioral scope and provenance

`Genuine/Calls.cs` is compiled against canonical reference declarations, then run against the actual actor. Focused tests cover type capabilities, valid and invalid string inputs, legacy Chinese tags, invariant and unusual platform tags, culture normalization and public values, read-only/no-user-override results, unsupported and null inputs, string versus descriptor serialization, subclass `Name` behavior, public/NRT surface, and a `TypeDescriptor` property consumer reading XML `xml:lang`. Context objects throw if accessed. The property fixture uses `TypeConverterAttribute(Type)` and checks that constructor identity explicitly.

The genuine Desktop 10.0.12 public-constructor probe, run with `COMPlus_ReadyToRun=0`, failed during native CRT initialization on Linux before the input matrix could run. Retain `records/genuine-public-oracle.jsonl`, `genuine-public-probe-receipt.json`, and `genuine-public-probe.sha256`; the missing dependency is `api-ms-win-crt-heap-l1-1-0.dll`. This is a blocked genuine oracle, not a behavioral pass.

The fallback is public MIT WPF v10.0.0 source guidance, retained as `Evidence/CultureInfoConverter.wpf-v10.cs.txt` with `Evidence/LICENSE.wpf.txt`, URLs in `Evidence/source-guidance.json`, and hashes in `records/source-guidance.sha256`. Public source: [CultureInfoConverter.cs](https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/CultureInfoConverter.cs). No private Microsoft state or bodies were inspected. `records/source-guidance-public-oracle.jsonl` records the source-guidance oracle observations.

Culture parsing comparisons use the host BCL `CultureInfo.GetCultureInfoByIetfLanguageTag`, with its platform culture database and exception behavior. Linux ICU acceptance and Windows NLS acceptance may differ. This evidence establishes the documented source-guidance behavior on the tested platform and canonical declaration compatibility; it does not establish genuine Windows runtime equivalence.

The first worker fixture incorrectly required repeated BCL calls for `und` to return the same reference. `records/first-worker-culture-identity-diagnostic.txt` retains the observation: references differ while public culture values agree. The corrected parsing fixture compares value equality and public fields; product source was unchanged. Earlier failed worker records remain diagnostic evidence and are not the accepted root result.

## Reproduction

Use the frozen root-built actor and prebuilt validation prerequisites; this command builds only the independent focused validation project, runs its plain and collector passes, checks the coverage receipt and metadata, and verifies frozen hashes:

```bash
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
bash validation/CultureInfoIetfLanguageTagConverter/rerun.sh \
  artifacts/input-culture-converters-composed-v12/actor root-v12
```

The command names the retained root prefix and will replace those output files; use a fresh prefix for a new diagnostic run. It requires the retained `RunEvidence`, metadata tool, canonical caller, and shared `ChangedCodeCoverage` gate outputs. Root owns producer builds; this guide does not authorize rebuilding the product or replacing the frozen actor. No new build or test run was performed for this documentation update.
