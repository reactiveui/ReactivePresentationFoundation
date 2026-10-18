# ResourceDictionaryInfo root results

Root disposition: **SCOPED PASS** on 2026-10-18 UTC. Raw evidence is retained under [`Evidence/root-v3824`](Evidence/root-v3824/). Its 149-row `MANIFEST.sha256` has SHA-256 `728c2722b8f26516f3af08dec2783c1c244a43a6b72b8c996c3af61ad570e5f7` and passed independent `sha256sum -c` verification.

## Bound repository inputs

| Input | Lines | Bytes | SHA-256 |
| --- | ---: | ---: | --- |
| `src/RPF.PresentationFramework/Diagnostics/ResourceDictionaryInfo.cs` | 57 | 3,746 | `df1622b9ffb22bae440a0a1582ceb351ff56deb2c1041ffd3012c9754adbd06f` |
| `tests/RPF.Presentation.Tests/ResourceDictionaryInfoTests.cs` | 233 | 14,148 | `74e28b1eb30945d4682371522b7db3599c378008b62b7de557901cb2e70bd25d` |
| `validation/ResourceDictionaryInfoParityV3824/changed-lines.json` | 8 | 139 | `605e82153121db0665d3664bfe81a23c7f5dedc40f41a9508f990fc6d10eed3a` |
| `validation/ResourceDictionaryInfoParityV3824/Guidance/SHA256SUMS.txt` | 6 | 519 | `e6372c518982223980113a1d328ce0ed54e99fcf5e5caad2b3745bd4c7aa1b25` |

The complete Phase A addition is ten files: one product, one test, seven guidance inputs, and one coverage selector. The product and focused test compile exactly once in each corresponding evaluated target, each test target references the owner project once, and guidance remains noncompiled. The scoped collision output is empty.

The Phase A package README patch produced 36 lines and 3,460 bytes, SHA-256 `57e2a322e382767b370ccee839948f44b05e1fbbc28170e876c2cbe720d6d92e`, with 12 consumer-documentation links and the target link once.

## Authority and evaluated owner

The pinned REF owner is SHA-256 `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8`, MVID `800492ad-d4f6-46d8-9b86-7fec4a69c9b4`. The pinned runtime owner is SHA-256 `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019`, MVID `eabbfb6a-5827-4079-836f-8bd5a531e293`.

All four owner evaluations record `AssemblyName=PresentationFramework`, `PackageId=RPF.PresentationFramework`, and `TreatWarningsAsErrors=true`. Each records `Diagnostics/ResourceDictionaryInfo.cs` once in `Compile` and no guidance compile item. All four test evaluations record `AssemblyName=RPF.Presentation.Tests`, warnings as errors, the focused test compile item once, the owner project reference once, and no guidance compile item. The corresponding project-reference and package-reference sets remain constant across targets; this cohort adds no dependency.

## Strict multi-target builds

| TFM | Product result | DLL SHA-256 | PDB SHA-256 | XML SHA-256 | MVID |
| --- | --- | --- | --- | --- | --- |
| `net8.0` | PASS; 0 warnings, 0 errors | `813ca2e7950f25422ae53ff29fa8ea00cadc80aa15914f91c11795e62331f356` | `dda49a34edf0c5c1f66abd86ac3d5e27da1218d8deb6abd90257751497e5e625` | `4be46451ede7c127a91863e786eac331de1c670a39258f3572ecd23f20953156` | `f8a67323-fc22-49af-960a-772c5aefd8c5` |
| `net9.0` | PASS; 0 warnings, 0 errors | `046e33337c31c6028beda7cc1c7b14fee8bb45c375f61fba2afc2a0e7f074fba` | `1cf331e5dbf7d8f1f01a4dbe0e11c1acfe667d37b7f216a3d60b900a809095c3` | `4be46451ede7c127a91863e786eac331de1c670a39258f3572ecd23f20953156` | `aa871127-e9e3-484b-b0d6-4b7329830b64` |
| `net10.0` | PASS; 0 warnings, 0 errors | `befeb50c54c7309a2879f28afdf0e2dd31d8f0824e77df2d3d36cb849e4ef7b1` | `d07e0ecdda1c95b14dcf1cb2de1c97cb10c95cb6d05935a10878ef505aa16a07` | `4be46451ede7c127a91863e786eac331de1c670a39258f3572ecd23f20953156` | `f55f1074-93b9-48be-9eb6-93a8776de528` |
| `net11.0` | PASS; 0 warnings, 0 errors | `6e045cb9e309d266505a6db617c9a3b6bea21b97c8a779e081631efe9c57576a` | `8b693e304faa704776d6d00688796bbb1a54bea80c2003af81ecdb5beae23be9` | `4be46451ede7c127a91863e786eac331de1c670a39258f3572ecd23f20953156` | `2c7b0ec1-0d71-4892-9752-e7c44ca2ddb1` |

The retained first attempts document the source `SST1642` issue and four test-only analyzer findings. The corrected source and test passed the final strict builds above.

## Focused tests and coverage

| TFM | Focused discovered / passed / failed / skipped | Runtime |
| --- | --- | --- |
| `net8.0` | `3 / 3 / 0 / 0` | .NET 8.0.31 |
| `net9.0` | `3 / 3 / 0 / 0` | .NET 9.0.20 |
| `net10.0` | `3 / 3 / 0 / 0` | .NET 10.0.13 |
| `net11.0` | `3 / 3 / 0 / 0` | .NET 11.0.0-rc.2.26504.105 |

The focused cases cover distinct references, null references, and complete reflected declared shape. The existing complete PresentationFramework suite was not repeated because the user limits repeated existing-code suites to hourly intervals. This execution therefore claims the strict builds and 12 focused new-code cases, not a new complete-suite pass.

The complete-file selector bound product SHA-256 `df1622b9ffb22bae440a0a1582ceb351ff56deb2c1041ffd3012c9754adbd06f`. Coverage recorded 10/10 executable lines (100%) and 0/0 branches (N/A), passing the 98% gate. The report hash is `031c03bdfe955333c170e329af5b080899cd4da8f8ab9ffe956eba6cb7a0fe81`; the receipt hash is `62ae25369ec2aeb953b0576946b29e6041de44b81a8275a3501cf9e9c206b5dc`.

The final negative control cleared all 20 duplicated target method/class line nodes and recomputed the enclosing aggregates. It recorded the selected product at 0/10 and the root at 5/42,520, so the gate rejected it with exit 1. Its report hash is `30420cc3c1a407b218044a9b871671a41f8161a112e420687b668a75aac01ace`; its receipt hash is `a0b0547e85d340abd6c879621f0089aa6a31e7e681ddcccd7d4b8dc21cc6e11c`. The retained C# mutator receipt is SHA-256 `bb047792f895c2ea5fdf8cf3517b2d9b3720821af9816279e0e7081a91153b03`.

## Metadata, private shape, IL, and controls

| Gate | Observed result | Evidence |
| --- | --- | --- |
| Candidate owner, type/base/interface/generic/flag profile | PASS on all four target profiles | `metadata/candidate-*-profile.txt` |
| Eight public rows, signatures, MethodSemantics, parameter metadata, and nullability | PASS | REF, runtime, and candidate profiles |
| REF placeholder and implementation constructor split | PASS | REF has the internal parameterless placeholder; runtime and candidates have the internal four-parameter constructor |
| Fields, accessors, attributes, debugger display, and matching-only IL | PASS | All four `metadata/runtime-candidate-*.diff` files are empty |
| Package assets | PASS | All four `package/profiles/runtime-*.diff` files are empty |

Separate source mutants were not compiled. Exact runtime-to-candidate profile equality and the focused reflection cases directly verify the selected shape and behavior; the coverage negative control verifies detection of a lost executable-line hit. No broader mutation-suite result is claimed.

## Genuine-reference caller and API baseline

The caller source is SHA-256 `22c0f6f91b44a8d93401aa0adb0573ae10c88fa6a2c67bd6559992cb4e51280b`; the built caller is SHA-256 `9bc548305ea11f00cfb6932bac24a8f924c0a2e6cfaa102dd3591a2877800135`. Its final build completed with zero warnings and errors against official WPF 10.0.13 reference assemblies. Its final run exited successfully against the candidate `net10.0` closure and printed that all four public properties preserved exact reference identity.

The scoped API report records baseline commit `eaae2c85b0e2d18777cd541cc5300da93f56896a`, one absent-to-present type, and eight public declaration rows: four properties and four getters. `ResourceDictionaryLoadedEventArgs`, `ResourceDictionaryUnloadedEventArgs`, and `ResourceDictionaryDiagnostics` are excluded. The retained collision report is empty.

## Package and licenses

The inspected archive is `RPF.PresentationFramework.0.1.0-preview.0.820.nupkg`, 2,198,953 bytes, SHA-256 `f1276885e5ae90029c778bdff5c90b9c9563b798f461e936aee680d94d457782`.

| Target asset | DLL SHA-256 | Normalized runtime diff |
| --- | --- | --- |
| `net8.0` | `03e04d70094bfadd97fab87e4c0da8cb962c0007a3a3a6bc40938bf02db6afc9` | empty |
| `net9.0` | `dffe0ed066e80e890b6f17cdeb7fb1c38a562b1db599892561b916bc158b634a` | empty |
| `net10.0` | `0aa8709045c003cd1b6652f50fa4fa0a9cd75a31ffca8b033be47d963dac9111` | empty |
| `net11.0` | `57b47d150bd356058cf1532d883cb32320aa486ba3a933d6fe51c3fed7b74c2e` | empty |

Each target dependency group contains `RPF.PresentationCore` `0.1.0-preview.0.820`, `AngleSharp` `1.8.5`, and `ReactiveUI.Primitives` `9.0.0`. The archive contains no test or validation entry. Its README is byte-identical to the live package README, has 12 consumer-documentation links and one target link. Its `LICENSE` is byte-identical to the repository license. The retained genuine WPF source and MIT notice are hash-bound in the evidence directory.

## Disposition and boundary

The scoped execution evidence passes. Root confirmed that the independent review identified no product or test defect and expressly waived its requested generalized evidence enhancements as disproportionate to this passive 57-line carrier. The complete existing suite and separately compiled source mutants were also waived under the user-directed hourly/scoped policy; the acceptance basis is the four-target strict build and focused-test matrix, exact selected runtime metadata/IL/raw-attribute equality, full new-file line coverage with the coherent negative control, package assets, genuine-reference caller, and scoped API accounting.

Application remains conditioned on tracked-row verification for all 149 manifest entries and a final allowed-diff check that excludes user-owned dirty and legacy untracked paths.

This record does not establish Loaded/Unloaded event payloads, `ResourceDictionaryDiagnostics`, producer events or enumerations, resource loading/unloading/lookup, BAML or URI resolution, assembly loading, dispatcher/application/theme/style/template/rendering behavior, native integration, genuine Windows UI execution, or whole-WPF parity.
