# Theme owners: SDK and package admission — 2026-10-18

The current 33-package catalog includes six theme owners. Actual validation passes 11 SDK evaluation tests, 42 focused package/loader/policy cases, 16 release CLI tests and genuine-reference-compiled binding for seven enums and 51 literals across all six theme owners. The complete changed executable scope passes the 98% requirement: 146/146 lines (100%) and 119/120 branches (99.1667%). These results do not establish a complete 33-package feed or an installed-SDK consumer.

This packet follows the [pure theme declaration packet](../theme-enums-2026-10-18/README.md) and historical [four-owner/27-package admission record](../enum-sdk-admission-2026-10-18/README.md). Their captured measurements remain independent and unchanged.

## Current source policy

| Package | Physical CLR owner | Theme declarations | Literals |
| --- | --- | --- | ---: |
| `RPF.PresentationFramework.Aero` | `PresentationFramework.Aero.dll` | `ScrollGlyph` | 7 |
| `RPF.PresentationFramework.Aero2` | `PresentationFramework.Aero2.dll` | `ScrollGlyph` | 7 |
| `RPF.PresentationFramework.AeroLite` | `PresentationFramework.AeroLite.dll` | `ScrollGlyph` | 3 |
| `RPF.PresentationFramework.Classic` | `PresentationFramework.Classic.dll` | `ClassicBorderStyle` | 17 |
| `RPF.PresentationFramework.Luna` | `PresentationFramework.Luna.dll` | `ScrollGlyph`, `ThemeColor` | 10 |
| `RPF.PresentationFramework.Royale` | `PresentationFramework.Royale.dll` | `ScrollGlyph` | 7 |

Nine changed product/test files register the owners in the solution, SDK selection, project map, inspection/release catalogs, exact payload policy and compatibility resolution, and update SDK/release/admission tests. `Sdk.props` is unchanged. Portable WPF Library/Exe selection includes all six packages at `RPFVersion`, using `VersionOverride` within central package management. Each source replacement independently requires portable WPF, `RPF_SOURCE_VERSION` and its own project `Exists` guard. There is no separate theme opt-in or prefix-based owner admission.

Catalogs contain 33 exact package IDs; release requires exactly thirty-three first-party packages. Exact enum-owner checks retain version 10.0.0.0, neutral culture, pinned full public key/flags, canonical four-framework DLL paths and existing four-owner rules. Inspection ID predicates are case-sensitive; release uses ordinal filenames; compatibility uses case-insensitive exact owner comparisons. Extracted bounded helper predicates preserve these policies.

## Actual builds and SDK evaluations

All receipts and unmodified stdout/stderr are in `builds/`; commands, executable hashes, elapsed times and timeouts remain in their original receipts.

| Root run | Actual result |
| --- | --- |
| Strict Release InspectPackages v3432 | Exit 0; zero warnings/errors; 10.3649 seconds |
| Strict Release Release v3432 | Exit 0; zero warnings/errors; 7.1623 seconds |
| Strict SDK build v3432 | FAIL: three style analyzer errors in `ReleaseTests.cs` (SST1442, SST1443, SST1147); zero warnings |
| Strict SDK build v3436 | PASS after `FixturePackageIdentity` extraction; 20.51 seconds |
| Strict compatibility build v3438 | PASS; 28.66 seconds |
| SDK NextEnumOwners tests v3438 | 11 PASS; zero failed/skipped; 19.8320 seconds |
| Updated release CLI tests v3444 | 16 PASS; zero failed/skipped; 37.93 seconds |
| Genuine-reference caller and host strict builds v3442 | Both PASS; zero warnings/errors |

The 11 SDK cases evaluate eight source/package, central-version and Library/Exe combinations plus three portable-WPF exclusions. They establish the tested SDK evaluation behavior. They are not installed-SDK builds, evaluated compiler-reference proof or separate missing-project scenario results. Source guards are retained as source policy without claiming those additional results.

## Actual packages, loader and policy

The ten actual archives originated at `/tmp/ten-enum-feed-v3437/` and are retained in `packages/`. Six theme packages and UIAutomationProvider were freshly packed in v3437; Provider contains the separately prepared interfaces. UIAutomationClient, ReachFramework and System.Printing retain byte-identical accepted v3351 packages. Original package/payload hash manifests and passing postchecks are in `admission/inputs/`; extracted net10 payloads are retained in `binaries/`.

The v3443 focused run passed 42/42 cases, zero failed/skipped, in 6.8671744 seconds on Linux net10.0/runtime 10.0.13. Four ten-owner parameterized methods cover actual packages, loader resolution/fail-closed probes, strict metadata/path policy, and archive policy; two direct cases cover exact/near-miss predicates and incomplete release. Archive observations record eight mutations per owner (80 total). Metadata-only fixtures remain explicitly identified. Actual-package observations record each canonical four-framework DLL path; original manifests pin the archives and extracted net10 payload hashes.

The actual ten-package subset was rejected with `Release requires exactly thirty-three first-party NuGet packages.` This is an incomplete-feed negative control. It does not validate a complete feed. `admission/run/` retains the receipt and logs, and `admission/observations/` retains unmodified observations. Root restored all eight instrumented actor DLL/PDB files and verified their original hashes; `admission/actor-restored-check.txt` records all eight passing checks.

## Complete changed executable scope

`coverage/coverage-scope.json` retains the reviewed v3441 scope. `coverage/changed-scope.json` retains actual v3443 line/branch measurements and source hashes. The selected scope includes complete predicates and policy helpers, plus catalog initializers, changed dispatch sites and the count diagnostic in InspectPackages, Release, PackageProjectMap and CompatibilityLoadContext. Existing branches within selected predicates remain included. It conservatively includes the unchanged release-count condition. Its positive complete-feed branch is the sole uncovered branch: 146/146 executable lines and 119/120 branches pass the 98% minimum.

The original Cobertura report is retained as `coverage/coverage.cobertura.xml.gz`; its uncompressed SHA-256 is `D8C8F79090B1843B7A5FCD6923A18700FDA292E969A6B24DCA1C137555A637D7`. These are changed-scope results, not whole-product coverage. SDK XML, solution entries and pure enum declarations have no executable denominator; zero branch denominators are N/A.

## Genuine-reference typed binding

The v3442 caller uses explicit reference aliases for six genuine WindowsDesktop 10.0.13 reference assemblies, preserving the five distinct assembly-owned `Microsoft.Windows.Themes.ScrollGlyph` types. Root's v3445 standalone .NET 10.0.13 host run passed: `genuine-binding/result/report.json` records `apiTypedBindingPassed=true`, seven typed enum signatures, 51 literal checks, parsing and roundtrips across six owners. Full raw reference metadata also matches for all seven enums (`rawReferenceMetadataMatches=true`).

`genuine-binding/` retains the actual run receipt/logs, inputs, caller bytes, candidate bytes, assembly-reference/signature evidence, runtime observations and raw comparison reports. Caller and candidate/reference hashes are in the unmodified report and inputs. Candidate net10 hashes can be related directly to the retained actual package payloads. Genuine authority bytes, upstream source provenance and full licensing remain in the earlier pure declaration packet; this packet retains hashes and links rather than duplicating genuine DLLs. `sources/genuine-caller/` retains caller/host source and licensing.

The host explicitly records `runtimeMetadataParityEvaluated=false`: it does not rerun or replace the earlier seven-theme runtime metadata comparisons. `nativeDenied=0` is an observed count, not evidence that native-denial handling was exercised. This managed execution is not an SDK package-consumer build.

## Retained scope and boundaries

`sources/actors/` retains the eight changed solution/SDK/actor/SDK-test files; `sources/fixtures/Focused/AdmissionCases.cs` is the ninth changed file, alongside the rest of the admission fixture. `builds/` also retains actual pack receipts, the failed v3432 SDK attempt, the corrected build and focused fixture build. Root must generate and verify the final packet integrity manifest after reviewing/copying this dossier.

The historical 27-package results (18 focused cases, 46 typed enum bindings, 109/109 lines and 88/88 branches) remain measurements of their original scope. The original four-owner metadata failures and all 27 UI Automation interface reference-comparison failures remain failures; this catalog extension neither normalizes nor waives them. Provider's new package bytes are identified separately from its earlier archive.

No full 33-package real feed, installed-SDK consumer, signing, publication, Windows execution, theme rendering, chrome controls, styles/resources, backend integration, COM activation, printer/spooler or UI Automation navigation result is claimed. The [theme guide](../../wpf-theme-enum-contracts.md) describes the supported declaration contracts; the earlier declaration packet retains four-target build and net10 reference/runtime metadata evidence.
