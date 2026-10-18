# UIAutomationTypes: seventeen-enum evidence, 2026-10-18

This evidence covers the current seventeen-enum `RPF.UIAutomationTypes` owner and its SDK/package/loader admission. It records actual root-run results, with complete retained raw outputs and bounded-process receipts. Private proposals are outside this snapshot. No result here establishes Windows UI Automation behavior, a native/provider backend, a complete release feed, certificate signing or publication.

| Actual check | Result | Retained evidence |
| --- | --- | --- |
| Strict owner build, net8.0/net9.0/net10.0/net11.0 | PASS; zero warnings/errors | `raw/uia-enum-owner-build-v3186/` |
| Exact complete raw candidate/genuine-runtime enum contracts | 17 PASS | `raw/uia-enum-metadata-v3190/*/compare-runtime/` |
| Exact complete raw candidate/genuine-reference enum contracts | 3 PASS, 14 expected FAIL | `raw/uia-enum-metadata-v3190/*/compare-ref/` |
| Genuine-reference-compiled caller replay on runtime 10.0.13 | PASS, seventeen enums, two guarded assemblies | `raw/uia-runtime-replay-v3212/` |
| Real four-framework package | PASS pack process; actual archive retained | `raw/uia-enum-pack-v3205/`, `package/` |
| SDK evaluation tests | 11 passed, zero failed/skipped | `raw/uia-sdk-evaluation-tests-v3236/` |
| Current compatibility build, full actual project graph | PASS; zero warnings/errors, 175.19 seconds | `raw/uia-compatibility-build-v3302/` |
| Current archive inspection actor / admission fixture builds | Both PASS | `raw/uia-inspect-actor-build-v3303/`, `raw/uia-admission-fixture-build-v3304/` |
| Current owner-admission tests with coverage | 13 passed, zero failed/skipped | `raw/uia-admission-coverage-v3309/` |
| Current four scoped coverage gates, minimum 98% | All PASS | `raw/uia-admission-coverage-gates-v3313/` |

The reference matches only `AutomationNotificationKind`, `AutomationNotificationProcessing` and `TreeScope`. The other fourteen mismatches reflect genuine reference/runtime COM-attribute differences. Both authorities and the candidate remain separate, complete raw observations; no attributes, constants, identities or fields were normalized away. Expected reference failures do not count as runtime passes. The all-types replay separately records its expected aggregate reference failure and exact runtime-contract success.

## Authority and provenance

Pinned genuine WPF version: 10.0.13. Genuine source commit: `4726a1a94599e1c2aa090f5326e2ca930f016c7d`; source archive SHA-256: `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac`.

| Input | SHA-256 |
| --- | --- |
| Genuine reference `UIAutomationTypes.dll` | `a57e6ec661984668630c3727c008802c454c79b72dec230ce6b9a6958c9d21a8` |
| Genuine runtime `UIAutomationTypes.dll` | `c3d11d351ff9ec736e611fa9aac7074af459bce9f9ac6f139c7f82356f3bf214` |
| Candidate net10.0 owner | `851c0c4344233a0e68b89126e0f2aa686bd9c9461899b242f5c0616c082105f9` |
| Retained genuine-reference-compiled caller | `5a4672d5e3663551c97390b967ecb9bb4df5d699f108f38c6c8113a9651df795` |

The upstream source URL is <https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationTypes/System/Windows/Automation>. `upstream/` retains the fifteen unmodified source containers containing all seventeen declarations (the window and text containers each contain two), plus the complete MIT license. Original source headers remain intact. `sources/RPF.UIAutomationTypes/` retains all seventeen adapted product source files, the project, full license and provenance notice. Upstream identifier/event implementation in these original containers is provenance material, outside the product implementation.

`sources/uia-fixture-runtime-scope-v3184/` and `sources/enum-metadata-gate-v3147/` retain the actual metadata/replay tool sources. Their source-only READMEs describe the original preparation state; the actual run receipts and outputs in `raw/` establish the results summarized here. `raw/uia-fixture-caller-build-v3211/` records the successful strict caller build after the full fusion-name reference guard correction. The caller was compiled against the genuine reference and retained unchanged for candidate execution. Its decoded owner AssemblyRef and all seventeen field/return/parameter signatures are in `caller.assemblyref-signatures.json`. The caller and candidate loaded from separately isolated directories; the host reads genuine Windows authorities as PE metadata and does not execute those assemblies. Runtime observations and physical identity/MVID/hash checks are preserved. The replay uses runtime 10.0.13 with ReadyToRun disabled and reports zero native requests denied; this is bounded managed binding evidence.

The actual nupkg is retained under `package/`. `binaries/` retains the unchanged caller, candidate, replay host and metadata gate; source and input pins remain in the raw replay artifacts. Its four DLLs and XML documents, licensing, owner identity/public key and lack of native runtime payloads were checked by the actual inspection/release actors. `sources/UIAutomationOwnerAdmissionV3149/` snapshots the current fixture; `sources/actors/` snapshots the four measured actors. `binaries/actors/` retains the actual measured DLLs and PDBs; their hashes match the current run's `actor-pre.sha256`. `binaries/admission-fixture/` retains the v3304 fixture and its admission caller. All four actor source hashes match the v3313 gate records.

The thirteen current tests comprise the original four admission cases, eight archive mutations made from copies of the actual package, and one other-package guard probe. Archive negatives cover duplicate or missing canonical DLLs, unexpected frameworks, `ref/`, `runtimes/`, `tools/`, uppercase `.DLL`, and a wrong owner path. The loader case records 45 guarded public-host calls, including lower/uppercase owner-name probes, and uses ordinal case-insensitive owner-name protection. The archive guard requires exactly one canonical DLL for each of the four target frameworks. The release-catalog case uses the actual new package and manifest-only fixtures for the other 22 entries. The eleven SDK evaluation cases remain the actual v3236 results against the same retained SDK rule and package bytes; they are not eleven full applications or platform runtime tests.

## Coverage scope and historical failure

| Changed actor scope | Lines covered/total | Branches covered/total |
| --- | --- | --- |
| `PackageProjectMap` catalog initializer | 25/25 | 0/0 (N/A) |
| `CompatibilityLoadContext` whole changed predicate | 4/4 | 18/18 |
| `InspectPackages` initializers, whole changed helper/predicate and call at line 450 | 29/29 | 22/22 |
| `Release` catalog initializers and whole changed predicate | 18/18 | 14/14 |
| Sum | 76/76 (100%) | 54/54 (100%) |

These denominators cover complete changed methods/initializers selected by the retained gate ranges, not the entire older actors. The whole-run percentages in unfiltered stdout are lower and remain retained; they do not contradict the explicitly scoped changed-code gates. Zero branch denominators are N/A. The enum product owner has zero methods; executable line and branch coverage for that data-only surface is N/A, not a fabricated 100% result.

`coverage/current-v3309.cobertura.xml.gz` is the current complete raw report compressed with deterministic gzip. Its decompressed SHA-256 is `58b2731ae8e754a6eb71c94d601a9f220b78cdd1c409c9944cd8e5443bc4c3a1`. All four v3313 result JSON files preserve source hashes, executable lines, branch counts and selected ranges. The unchanged threshold is 98% for both nonzero denominators.

The earlier actual v3263 Release result failed: 13/13 scoped lines but 35/36 branches (97.2222%). `raw/uia-admission-coverage-v3263/`, its full compressed report, and `raw/release-predicate-branch-review-v3269/` preserve that history. Following review, the live Release predicate retains ordinal `StartsWith("RPF.")` and uses ordinal `Equals` for the seven canonical names instead of compiler string-pattern dispatch. The passing v3283 report and v3284 gates, including `coverage/current-v3283.cobertura.xml.gz`, are historical evidence preceding the archive/casing changes; they are not the current admission result. The v3309 run and v3313 gates above establish the current result. Earlier failures were never relabeled or removed.

## Negative controls

Three fresh mutant replays in `raw/uia-mutant-replay-v3297/` each correctly rejected at the exact genuine-runtime contract gate (process exit 2). The mutations change a `TextUnit` literal, remove `TreeScope` Flags, and add Flags to `SynchronizedInputType`. Each retained `runtime-contract-comparison.json` records `passed=false` with `expectedPassed=true`; stderr identifies selected enum runtime metadata differences. No passing replay report was emitted. These are accepted rejection controls, not successful candidate runs. Full raw reference, runtime and mutant contracts, inputs, caller-signature checks, logs and receipts are retained per mutant. Their actual binaries are under `binaries/mutants/`, source proposals under `sources/uia-enum-negative-sources-v3224/`, and successful identity-correct mutant build receipts under `raw/uia-mutant-build-v3293-*/`.
The earlier `raw/uia-mutant-replay-v3291/` attempt rejected before contract comparison because its generated assembly version was absent. It is historical setup-failure evidence and is excluded from the three accepted contract rejection controls. The v3293 builds enable `GenerateAssemblyInfo=true` so the canonical 10.0.0.0 assembly version is emitted before the v3297 comparisons.

## Integrity and reproduction

`SHA256SUMS` pins every retained file in this directory except itself and also pins the public guide. Verify it from the repository root with `sha256sum -c docs/validation/uiautomation-enums-2026-10-18/SHA256SUMS`. The local `.gitattributes` disables text normalization and blank-line whitespace warnings to preserve upstream and raw log bytes. Compressed coverage preserves every original XML byte after decompression. Receipts retain the original absolute process paths, arguments, time bounds, exit codes and stdout/stderr locations; their copied sibling logs provide the corresponding bytes. Scratch and `/tmp` paths describe the original run environment and are not prerequisites for reading the retained evidence.

Root owns managed execution and final verification. Reproduction requires the pinned genuine reference/runtime authorities, the matching .NET runtimes/SDK and the fixture input configuration. Preserve full raw observations and independently verify pins; never rebuild the retained caller against candidate declarations. The original fixture recipe lists additional rejection controls as requested checks; only fresh retained actual run artifacts can establish that they were exercised.

The retained caller build binlog supplies compiler/reference-resolution provenance in addition to the bounded-process receipt. `sources/Sdk.targets` and `sources/SdkTests.UIAutomationOwner.cs` snapshot the SDK admission rule and test source. Actor source hashes independently match the four coverage gate result files.

The [independent admission review](raw/uia17-admission-final-review-v3317/README.md) passed this 23-package scope. The production metadata inspector retains its existing broad first-party assembly-name policy; the archive guard enforces the four canonical DLL paths and cardinality. It does not enforce UIAutomationTypes-specific version/key identity or reject all other supported owner bytes under those filenames. The focused actual-package checks independently verified the exact owner name, version, culture and full public key for every framework payload. The wrong-owner-path mutation checks the filename policy, not wrong-owner bytes at a canonical filename.

The [retained seventeen-enum guide](guide-at-seventeen-enums.md) preserves the guide published with this snapshot. The [current guide](../../wpf-uiautomation-enum-contracts.md) and [eight-enum extension record](../uiautomation-additional-enums-2026-10-18/README.md) describe the later twenty-five-enum owner; this dossier's original binaries and measurements remain unchanged. Its manifest now pins the retained historical guide rather than the evolving current guide.
