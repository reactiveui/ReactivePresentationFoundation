# XmlLanguage validation

This fixture checks `XmlLanguage` and `XmlLanguageConverter` against canonical Windows Desktop 10.0.13 declarations and a root-built PresentationCore actor. The [behavior guide](../../docs/xml-language.md) explains tag parsing, culture fallback, caching, and conversion. Results below are frozen evidence from 2026-10-16, composed actor v11.

## Accepted root review

The independent root review is retained as [root-v11-run.log.gz](records/root-v11-run.log.gz), copied from `artifacts/root-xml-language-review-v11.log`. Its separate `records/root-v11-*` files must remain distinct from the worker's `records/actor-*` evidence.

| Check | Retained root result |
| --- | --- |
| Plain focused tests | [10 passed, 0 failed, 0 skipped](records/root-v11-plain.txt) |
| Coverage focused tests | [10 passed, 0 failed, 0 skipped](records/root-v11-coverage.txt) |
| Complete two-file executable lines | 89/89, 100% |
| Complete two-file branches | 67/68, 98.5294117647% |
| Coverage gate | [PASS at 98%](records/root-v11-coverage-receipt.json) |
| Canonical declaration comparison | [Both types matched](records/root-v11-metadata-comparison.json) |

Coverage comes from one unfiltered actual-DLL Cobertura collection, retained as [compressed raw XML](records/root-v11-coverage.cobertura.xml.gz), with whole files selected in [coverage-manifest.json](records/coverage-manifest.json). There are no module, member, or source collection filters and no merged reports. The collector's whole-assembly summary includes unrelated PresentationCore code; the gate receipt measures the complete two-file scope. The uncovered branch is `XmlLanguage.cs` line 197's specific-culture error-factory arm after a platform argument exception in specific-culture creation/resolution. Retained ICU probes could not trigger it. Ordinary specific-culture failures and their messages are covered.

The root-built actor is `artifacts/mouse-language-composed-v11/actor`. Its strict product builds succeeded with zero warnings and zero errors: [PresentationCore, 47.42 seconds](records/product-build/pc-build.log) and [PresentationFramework, 135.72 seconds](records/product-build/pf-build.log). The same directory retains actor hashes and source/dependency guards before and after the builds.

## Identity and test scope

`Genuine/Calls.cs` is compiled against canonical reference assemblies and used as a typed consumer of the actual actor. `RunEvidence` compares actor DLL/PDB and canonical caller files with runner copies before launching, records paths, SHA-256 and MVID, and passes the identity to the child. Tests assert loaded actor/caller paths and MVID. The collector may rewrite runner files during instrumentation; pristine runner hashes are checked outside collection. Root [plain](records/root-v11-plain-before.json) and [coverage](records/root-v11-coverage-before.json) prelaunch manifests and their corresponding `*-runtime.json`/`*-after.json` records retain loaded identity, actor preservation, and exact post-collection restoration.

The ten tests cover ASCII normalization and concurrent interning; grammar/null boundaries; empty/und invariant equivalence; platform cultures and read-only caches; equivalent failures and longest-prefix fallback; converter capabilities and exceptions; lazy CurrentCulture/custom-formatter errors and failed-equivalent caching; `TypeDescriptor`/`xml:lang`/`InstanceDescriptor` integration; and public metadata. The declaration comparison additionally checks public/protected methods, properties/accessors, interface lists, flags, parameter names, NRT attributes, and constructor-aware attribute identity. `TypeConverterAttribute(Type)` must match as a constructor, not merely as text payload.

Frozen SHA-256 identities from [source](records/frozen-source.sha256) and [canonical caller](records/frozen-caller.sha256):

| File | SHA-256 |
| --- | --- |
| `XmlLanguage.cs` | `8f00bfd68481b75e4caa8701d75bf95252fc1a681673f4fc3f21856fa6de1b5b` |
| `XmlLanguageConverter.cs` | `57baa7275055403bec7040d847269147c82f1f95e15fcfd28b85b8376921e5c4` |
| `XmlLanguage.Genuine.dll` | `20ddc506e523eb1ba6bdf37264a4180e89b418764400ce9dcd9ccedf104c2642` |
| `XmlLanguage.Genuine.pdb` | `7f1b92f07e9915f3a827a3d4510c928896ccb663ae0b78f905bb55d05b19444a` |

The root actor PresentationCore MVID is `1eac6543-127b-44f4-9fcb-7bbea12c076f`; its DLL SHA-256 is `0e940356023fab826e4ebb40ab15a42051fb0fb20f663c6c2887be3f3a43178f`. Full dependency identities are in the manifests.

## Genuine probe and source guidance

[genuine-public-oracle.jsonl](records/genuine-public-oracle.jsonl) retains genuine Desktop 10.0.12 public-call failures with `COMPlus_ReadyToRun=0`: PresentationCore's native module initialization requires unavailable `api-ms-win-crt-heap-l1-1-0.dll`. The [initial default-ReadyToRun attempt](records/genuine-public-oracle-first-default-readytorun.jsonl) is also retained. Neither attempt establishes native behavior parity.

Explicitly allowed public MIT WPF v10.0.0 guidance is retained in `Evidence/`: original `XmlLanguage`/converter source, PresentationCore resources, and license. [source-guidance.json](Evidence/source-guidance.json) records upstream URLs and platform limits; [source-guidance.sha256](records/source-guidance.sha256) pins all four retained files. `SourceGuidanceOracle` compiles the unmodified sources with a resource/`SR.Format` adapter. Its [supplementary output](records/source-guidance-public-oracle.jsonl) demonstrates Linux ICU results and custom formatting, including one formatting call for specific lookup after an equivalent failure. It is separate source-guidance evidence and cannot replace the blocked genuine oracle.

## Preserved corrections

The rejected [v9 receipt](records/v9-unreachable-icu-catch-receipt.json) reports 78/80 lines (97.5%), despite 58/58 branches; its [test log](records/v9-unreachable-icu-catch-test-log.txt), compressed report, and source manifest remain retained. It did not meet the 98% line gate. The [v10 source manifest before the cache correction](records/v10-before-cache-correction-source.sha256) preserves the superseded implementation identity. Review found that correction before behavioral acceptance; this manifest is historical source evidence, not a failing v10 run. Final v11 checks cover the failed-equivalent cache and lazy formatting correction.

The [first v11 formatter-test failure](records/v11-c-posix-culture-test-assumption-failure.txt) was a test assumption: ICU maps `c` to the POSIX/invariant culture. The final test uses `b` for an unsupported equivalent lookup and passes in both root runs. The [first plain BCL identity correction](records/first-plain-global-bcl-identity-test-correction.txt) and [empty metadata input orchestration failure](records/v11-metadata-empty-input-orchestration-failure.txt) are retained separately. The successful root metadata comparison above is the final result.

## Reproduce against the frozen actor

From the repository root, after activating the supplied toolchain, the exact root rerun command is:

```sh
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
bash validation/XmlLanguage/rerun.sh /workspace/ReactivePresentationFoundation/artifacts/mouse-language-composed-v11/actor root-v11 > artifacts/root-xml-language-review-v11.log 2>&1
```

`rerun.sh` checks frozen source/caller hashes, builds validation projects only, creates a separate runner directory, executes plain and unfiltered coverage runs, applies the shared changed-code gate, compares canonical metadata, compresses raw XML, and rechecks the frozen inputs. The root owns product builds. Preserve existing accepted records before repeating the command; a new record prefix keeps follow-up evidence separate.
