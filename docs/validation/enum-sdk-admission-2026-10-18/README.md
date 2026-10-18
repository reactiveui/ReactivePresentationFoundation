# Four enum owners: SDK and package admission — 2026-10-18

Historical 27-package admission record. Its measurements and retained inputs describe the four-owner section at capture time. Current six-theme/33-package source policy and fresh validation are tracked in the separate [theme SDK admission record](../theme-sdk-admission-2026-10-18/README.md); the results below are not measurements of that later scope.

Four additional owners are registered in the 27-package catalog; all 18 focused admission cases and 46 genuine-reference-compiled typed enum bindings pass. The measured changed scope passes 109/109 executable lines and 88/88 branches (100% each). This record separates SDK selection, package and loader policy, typed binding, and enum metadata results.

| Package | Physical CLR owner | Selected enums | Genuine runtime metadata | Genuine reference metadata |
|---|---|---:|---|---|
| `RPF.UIAutomationClient` | `UIAutomationClient.dll` | 3 | 3 PASS | 3 PASS |
| `RPF.UIAutomationProvider` | `UIAutomationProvider.dll` | 1 | 1 PASS | 1 FAIL: runtime COM attributes |
| `RPF.ReachFramework` | `ReachFramework.dll` | 28 | 28 PASS | 25 PASS; 3 FAIL: runtime COM attributes |
| `RPF.System.Printing` | `System.Printing.dll` | 14 | 14 FAIL: `BeforeFieldInit` | 14 PASS |

These are the existing net10.0 complete symbolic contract comparisons against pinned genuine WPF 10.0.13 bytes. The four reference failures remain failures: `NavigateDirection` retains runtime `ComVisible(true)` and `Guid`; `ConflictStatus`, `PrintTicketScope`, and `BaseDevModeType` retain runtime `ComVisible(false)`. Every Printing runtime failure is the TypeDef `BeforeFieldInit` bit, not `[Flags]`. No normalization or waiver converts these failures into parity. Each enum owner has zero executable methods/bodies: enum executable line/branch coverage is N/A.

## Actual SDK evidence

Root's `four-owner-sdk-build-v3365` strict Release net10.0 build of `RPF.Sdk.Tests` and `four-owner-compat-build-v3371` strict Release net10.0 build of `RPF.Wpf.Compatibility` both exited 0 with zero warnings and errors. Root's `four-owner-sdk-tests-v3368` run passed 11 tests, zero failed/skipped: eight source/package, central-version and Library/Exe selection combinations plus three exclusions outside portable WPF. These are real SDK evaluation tests, not package-consumer execution. Exact commands and tool hashes are in the retained build and test receipts.

Source changes add these owners to SDK package selection and source project references, package catalogs, release count/payload policy and compatibility resolution. A 27-entry catalog is not a verified complete 27-package feed.

## Actual package and loader evidence

Root's final `four-owner-admission-coverage-v3393/run/` receipt and unchanged stdout report 18/18 focused cases passing, zero failed/skipped, on Linux net10.0 using runtime 10.0.13. The four actual packages were from `/tmp/four-enum-feed-v3351/`; observations retain the exact archive paths and canonical four-framework DLL paths. Cases cover four actual-package positives, four loader cases, four strict-policy cases, four archive-policy cases, one predicate/path case, and one incomplete-release case, including unrelated-package identity assertions. Archive cases exercise 32 mutations of actual package copies; strict metadata negatives are explicitly identified as metadata-only fixtures. The actual four-package set was rejected with `Release requires exactly twenty-seven first-party NuGet packages.` This is an incomplete-feed negative control.

Root restored and hash-checked all eight instrumented actor DLL/PDB files after the run. `/workspace/scratch/four-owner-admission-coverage-v3393/changed-scope.json` records 109/109 executable lines and 88/88 branches (100% each), passing the 98% minimum for the reviewed v3389 changed-scope manifest. It records selected source ranges/hashes and coverage report SHA-256 `53A694E3990C858E2269C88F475FE6804AF16430A55AAE303F0E013DFF0D4538`. These are changed-scope measurements, not whole-product coverage: final whole-actor line coverage is 21.1% overall. Enum declaration coverage remains separately N/A.

## Actual typed binding evidence

Root's `four-genuine-caller-build-v3385` strict Release caller build passed with zero warnings/errors. The caller compiled against genuine WindowsDesktop 10.0.13 references, then root's `four-genuine-binding-v3391` standalone .NET 10.0.13 host run exited 0. Its `result/report.json` records `apiTypedBindingPassed=true`, 46 enums across four physical owners, with typed signatures, literal checks, parsing and roundtrips. `runtime.observations.json`, caller assembly-reference/signature evidence, raw candidate/reference comparisons and exact caller/candidate/reference hashes are retained beside it. The report identifies candidate paths under `/tmp/four-genuine-binding-v3390/candidates/`; it does not claim a complete SDK package-consumer application.

The report retains `rawReferenceMetadataMatches=false` and names all four COM-related differences; `runtimeMetadataParityEvaluated=false` explicitly preserves the independent 14 Printing runtime failures. `nativeDenied=0` is an observed count, not proof that a native-denial path was exercised. This was managed execution on Linux; no backend or Windows behavior follows.

The earlier v3390 host setup attempt failed a BCL physical-path guard because of the SDK host's symlink path. Retain that failed setup receipt separately; root reran successfully with the standalone runtime in v3391. It is not a product defect or a passing result.

## Evidence and remaining work

- This packet retains actual archives and extracted candidates in `packages/` and `binaries/`, original receipts and observations in `admission/` and `genuine-binding/`, and complete changed-source scope, compressed coverage and measurements in `coverage/`. `sources/` retains the actors, SDK selection and admission fixtures, and genuine-reference caller. SHA-256 manifests pin the retained bytes. Extracted net10 payload hashes equal the metadata-tested candidate hashes.
- Complete 27-package feed inspection, signing, publication and Windows behavior: no result is claimed.

## Owner records

The [ReachFramework guide](../../wpf-reach-enum-contracts.md), [Printing guide](../../wpf-printing-enum-contracts.md), and [UI Automation guide](../../wpf-uiautomation-client-provider-enums.md) explain declaration scope and link to their dated metadata packets. Those packets retain genuine authority hashes, current-source snapshots, full WPF MIT licenses, raw metadata comparisons and strict four-target owner build receipts. Package admission must retain those sources and licenses and identify the new measured payloads separately.

The passing package, loader and binding results establish their tested policy and managed contracts only. They do not resolve Printing runtime metadata differences or establish printer/spooler, XPS, UI Automation navigation, COM activation, rendering or Windows execution behavior.
