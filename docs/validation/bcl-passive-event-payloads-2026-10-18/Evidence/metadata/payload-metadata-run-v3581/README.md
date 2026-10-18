# Six passive payload/delegate metadata plan v3561

READY for root review/execution; source preparation only. No managed execution, build, test, authored-script execution, syntax check, Git, or live product/document write was performed. No six-type extraction, comparison, or body-proof success is claimed.

Use unchanged binary `/tmp/abstract-metadata-build-v3350/bin/AbstractContractMetadata/release/AbstractContractMetadata.dll`; its complete runtime files, MetadataLoadContext dependency and authority TSVs are pinned in `tool-inputs.sha256`. Source authority remains `/workspace/scratch/abstract-contract-metadata-tool-v3340/FullMetadata.cs`, `PinnedMetadataProfile.cs`, and `AbstractBodyProof.cs`. Existing v3515 runner and exact actor inventories are copied under `captured/` for review.

Root invocation after independently reviewing `packet-pins.sha256` and its printed hash:

```sh
bash /workspace/scratch/payload-metadata-plan-v3561/run-root-only.sh ROOT_REVIEWED_PACKET_PINS_SHA256
```

Run under root's existing bounded-process mechanism. Stage must be absent: `/tmp/payload-six-metadata-v3561`. Script performs no build and does not execute product assemblies. It invokes the existing metadata tool 33 times: 18 extracts (six types × three actors), 12 exact raw contract comparisons (reference/candidate and runtime/candidate for each type), and three body-proof operations (one per actor, each selecting exactly three delegates). Process exit rows and JSON/stderr remain under stage `results/`, including failed comparisons. Extraction failure is a blocker, never a passing mismatch result.

## Captured inputs and physical owners

`targets.tsv` has six complete names: four ReachFramework payload/delegate types and two PresentationFramework types, matching v3547. Constructor `canceled`/`cancelled` spelling and all four generated delegate methods remain covered by the unchanged exact comparator. Reference annotations, nullable metadata, attributes and parameter names are not normalized or stripped. Payload private fields are outside this public/protected contract comparison; their intentional readonly deviation does not imply private parity.

`candidate-sources.tsv` pins 11 specific DLLs. Seven are current physical product binaries from `/tmp/default-parse-build-v3482/bin/<project>/release_net10.0/`, including BOTH newly built ReachFramework.dll and PresentationFramework.dll, plus RPF.Core, System.Xaml, WindowsBase, manipulation and PresentationCore. Four are unchanged v3515 profile closure bytes (UIAutomationTypes, UIAutomationProvider, UIAutomationClient, System.Printing); they are explicitly pinned and are not described as newly built product. System.Printing is the historical supporting assembly from the v3370 four-owner runtime fixture. These are required by the unchanged owner-profile inventory even though these selected payload signatures need no printing or UIAutomation type. No fallback, guessed external dependency or unlisted sibling DLL is admitted. A claim that every primary is a current v3482 product binary would be false.

The new selected API dependencies are BCL AsyncCompletedEventArgs/ProgressChangedEventArgs/Exception and the already-existing Reach XpsWritingProgressChangeLevel. Candidate target AssemblyRefs and actual dependency resolution still require root inspection of captures; this source plan does not assert resolution succeeded. In particular the existing profile disallows System.Windows.Extensions.dll as a primary, despite that assembly being present beside PresentationFramework. If extraction requests that dependency, preserve the failure and report a profile/source authority blocker; do not insert a name or silently fall back to official WPF. The unchanged profile accepts precisely the captured 11 required names and optionally four named historical external libraries; none of the latter is included here.

All three actor manifests retain exactly 167 genuine .NET 10.0.13 core-reference rows and hashes. Reference uses all 50 official desktop reference DLLs; runtime uses nine official owner DLLs. Actor manifests and target lists are captured, not invented successful profiles. Their exact hashes are in `packet-pins.sha256`; runtime/reference paths remain the pinned v3415 stage. The runner verifies every consumed DLL before use and again afterward, and compares selected official owner bytes against pinned NuGet package entries. Licensing and nuspec evidence is retained under `captured/`.

Official selected owner SHA-256:

| Actor | ReachFramework.dll | PresentationFramework.dll |
| --- | --- | --- |
| reference | e0778034b9a4f63dd36c01c0be81bd30eed44587094a63798d0283242e46e482 | bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8 |
| runtime | cf1d5720787ef5b35271db8a2b4a22cdbe7a6f7dba28ca69e293c8e1fe89d921 | c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019 |

Runtime archive is `/tmp/genuine-wpf-runtime-v2169/official-runtime.nupkg`, SHA-256 af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2. The two ref packages are pinned independently in the runner. Raw metadata is a Linux read of genuine PE bytes; no Windows behavior or service execution is evidenced.

## Required acceptance and blockers

All 33 tool operations must exit zero; each of 12 comparison JSONs must have `passed: true` and `rawEqual: true`. Review all six captured contract owners, full constructor/getter/delegate surfaces and attributes. Leaf/cardinality mutation rejection counts are emitted by the unchanged comparator and must remain nonzero. Comparator covers declared public/protected members; inherited BCL behavior remains the separate test/replay scope.

Each body-proof JSON must have top-level accepted true and three accepted results. Every delegate must be sealed MulticastDelegate with exactly .ctor/Invoke/BeginInvoke/EndInvoke, zero RVA for every declared method (including nonpublic), runtime-managed implementation flags, and no P/Invoke. That proves zero authored executable bodies only for the three selected delegate TypeDefs. It provides no authored payload coverage and does not exempt payloads from complete-file >=98% line/branch root measurement. No zero-branch denominator is assumed.

Current blockers: root has not executed this packet; target binary bytes can change during root builds; prior scratch stages/tool/package files must remain available. Any byte change causes pin rejection and requires a newly reviewed map/manifests/packet hash. Any exact metadata difference must remain visible and be resolved at source or recorded as non-parity; do not filter SuppressMessage, compiler-generated delegate attributes or nullability. The four auxiliary primaries are historical validated-profile inputs, not evidence of current whole-product closure. Actual accepted runtime behavior, genuine caller binding and coverage remain root work outside this metadata packet.
