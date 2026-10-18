# UIAutomationTypes: eight additions and twenty-five-enum replay, 2026-10-18

This packet records actual root-run validation of eight added enums (61 literals) and the resulting twenty-five-enum `RPF.UIAutomationTypes` owner. The [historical seventeen-enum packet](../uiautomation-enums-2026-10-18/README.md) retains earlier SDK/admission, coverage and rejection-control results. Its binaries and results describe that older snapshot. This extension establishes portable managed enum contracts and binding on Linux; it establishes no Windows provider behavior, native backend, whole UI Automation API parity, complete release feed, certificate signing or publication.

| Added namespace | Types |
| --- | --- |
| `System.Windows.Automation.Text` | `AnimationStyle`, `BulletStyle`, `CapStyle`, `FlowDirections`, `HorizontalTextAlignment`, `OutlineStyles`, `TextDecorationLineStyle` |
| `System.Windows.Automation.Provider` | `ProviderOptions` |

All eight are physically defined in `UIAutomationTypes`. The [current guide](../../wpf-uiautomation-enum-contracts.md) lists all twenty-five public types. Counts here exclude the separate PresentationCore automation contracts.

| Actual check | Result | Retained evidence |
| --- | --- | --- |
| Strict owner build, net8.0/net9.0/net10.0/net11.0 | PASS; zero warnings/errors, bounded elapsed 14.15 seconds | `raw/uia25-owner-build-v3329/` |
| Genuine-reference caller and independent host builds | Both PASS; zero warnings/errors | `raw/uia25-caller-build-v3327/`, `raw/uia25-host-build-v3328/`, `raw/uia25-caller-v3327.binlog` |
| Independent fixture source review | PASS; source review, not execution | `raw/uia25-fixture-review-v3331/REVIEW.md` |
| Full twenty-five-enum exact raw runtime comparison and compiled-caller replay | PASS; enumCount=25, runtime 10.0.13, two guarded assemblies, nativeDenied=0 | `raw/uia25-runtime-replay-v3337/` |
| Full twenty-five-enum exact raw reference comparison | Expected FAIL, explicitly recorded separately | `raw/uia25-runtime-replay-v3337/results/reference-comparison.expected-failure.json` |
| Eight individual exact raw runtime comparisons | 8 PASS | `raw/uia25-extra-enum-metadata-v3341/*/runtime-comparison.json` |
| Eight individual exact raw reference comparisons | 1 PASS (`ProviderOptions`), 7 expected COM-attribute mismatches | `raw/uia25-extra-enum-metadata-v3341/*/reference-comparison.json` |
| Actual four-framework package creation | PASS; actual archive retained | `raw/uia25-pack-v3338/`, `package/` |
| Current actual-package check | 1 test PASS; zero failed/skipped | `raw/uia25-package-check-v3342/` |

The current owner has exactly twenty-five non-module TypeDefs, no exported forwarders and zero MethodDefs. Complete raw contracts retain underlying type, literal bytes, flags, COM attributes and full assembly identity/public key. No attributes or constants are removed. Fields and type lists are ordered by name for comparison; physical metadata-row or reflection enumeration order equality is not claimed. `FlowDirections`, `OutlineStyles` and `ProviderOptions` have Flags; the four negative-sentinel enums retain their genuine values. `TextDecorationLineStyle` retains its missing value 10. The strict build accepts the scoped analyzer suppressions needed to preserve that genuine API.

The seven text additions differ from the reference in genuine runtime COM attributes; `ProviderOptions` matches both authorities. Combined with the historical 17 individual reference comparisons, the authority shape is 4 exact reference matches and 21 COM-attribute mismatches. That 4/21 breakdown combines old and new individual evidence; it is not a fresh twenty-five-case individual run. The current aggregate replay independently compares all twenty-five raw runtime contracts exactly and explicitly records its expected aggregate reference failure. Expected reference failures never count as runtime passes.

## Authority, source and binaries

Genuine WPF version: 10.0.13. Source commit: `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; source archive SHA-256: `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`.

| Pinned input | SHA-256 |
| --- | --- |
| Genuine reference `UIAutomationTypes.dll` | `a57e6ec661984668630c3727c008802c454c79b72dec230ce6b9a6958c9d21a8` |
| Genuine runtime `UIAutomationTypes.dll` | `c3d11d351ff9ec736e611fa9aac7074af459bce9f9ac6f139c7f82356f3bf214` |
| Current net10.0 candidate owner | `8c7e796543ef2e341864673b60ae16752517fb2afa1dba6c63a0d88837887d41` |
| Current genuine-reference-compiled caller | `65cdb4e94e80ead64d5d567e95d4e23152f892ed868bf76e94c13c10fdbcb293` |

`upstream/` retains unmodified `TextEnums.cs`, `IRawElementProviderSimple.cs`, reference source `UIAutomationTypes.ref.cs`, and the complete MIT license from the eight-enum proposals. Source: <https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/UIAutomation>. Original upstream containers include implementation outside the enum scope; retaining them as provenance adds no product API. The historical packet retains the originals for the first seventeen enums. `sources/RPF.UIAutomationTypes/` snapshots the complete current twenty-five-enum product, project, license and notice.

`sources/uia-25-caller-source-v3267/` contains the actual caller/host source, project guards and full delta from the earlier fixture. Its source-preparation README describes then-pending checks; actual receipts in this packet establish only the results reported above. The caller build uses the full genuine fusion identity, SpecificVersion=true, Private=false, the genuine reference HintPath and SHA256 guard. The retained binlog records compiler/reference resolution. The retained caller was not rebuilt against the candidate. `caller.assemblyref-signatures.json` independently records its genuine owner AssemblyRef and all twenty-five field/return/parameter signatures.

`binaries/` retains that caller, the current owner, replay host/runtime configuration and metadata gate. `sources/enum-metadata-gate-v3147/` retains the gate source. The full replay retains three separate raw contracts (reference, runtime, candidate), both comparisons, runtime observations, source pins and independently pinned inputs. Genuine Windows authorities are read as PE metadata and never executed. Runtime 10.0.13 with ReadyToRun disabled executes only caller and candidate in the guarded load context, from two isolated single-DLL directories. Exact BCL identities, input/source hashes, physical assembly identity/MVID/location, duplicate-owner and native-request guards remain active. nativeDenied=0 reports no native request; it is not a native-provider test.

## Package, admission and coverage boundaries

The actual `package/RPF.UIAutomationTypes.0.0.0-preview.0.nupkg` contains four canonical framework DLLs and XML documentation. The current single-package check validates all four payload identities/full public keys, raw PE validity, documentation, licensing, absence of native runtime payloads, inspection and release paths, and equality of its net10.0 DLL with the replay candidate. Its `inputs.json` identifies the existing admission caller, seventeen-enum genuine caller and inspection/release actors used by that test. The separate v3337 replay is the new all-twenty-five binding result. This check exercises release payload selection for the actual archive. The historical release-catalog case supplied manifest-only fixtures for the other 22 catalog entries; it was not rerun here. This is one actual package check rather than a complete-feed validation.

The package catalog remains at 23 IDs under the previously accepted SDK/admission change `7b5d3e15`. Historical eleven SDK and thirteen focused admission test results and changed-actor coverage gates remain in the seventeen-enum packet; they were not rerun for this extension. The archive guard checks canonical filenames/cardinality, not UIAutomationTypes-specific version/key identity for arbitrary bytes at those names. The actual-package check separately verifies this archive's precise identities.

The compiled current owner has zero methods. Executable line and branch coverage for these data-only enums is N/A, not 100%; no executable implementation was added. No new coverage measurement is claimed for the caller/host tools. The three v3297 mutant rejection controls in the historical packet used the older seventeen-enum baseline. They establish no current twenty-five-enum rejection-control run. The expanded fixture's additional requested rejection recipe is also not executed evidence.

## Integrity and reproduction

`SHA256SUMS` uses repository-root-relative paths and pins every file in this packet except itself, plus the current guide. Root verifies it from the repository root with `sha256sum -c docs/validation/uiautomation-additional-enums-2026-10-18/SHA256SUMS`. The local `.gitattributes` preserves raw/upstream bytes and allows their existing whitespace. The historical manifest pins its retained seventeen-enum guide snapshot; this packet pins the current twenty-five-enum guide.

Bounded-process receipts retain original absolute commands, paths, timing, exit codes and sibling stdout/stderr bytes. The individual v3341 metadata JSONs are retained verbatim; that directory contains no separate process receipts. The full v3337 replay has its own bounded execution receipt and complete raw twenty-five-type observations. Original `/tmp` and scratch paths identify the execution environment, not prerequisites to read this packet. Reproduction requires the pinned genuine authorities and matching SDK/runtime, root-reviewed sources and fresh private inputs/directories; source/input pins must be re-established if paths change. Root owns managed execution and final verification. Never compile the retained caller against candidate declarations or substitute historical results for fresh execution.
