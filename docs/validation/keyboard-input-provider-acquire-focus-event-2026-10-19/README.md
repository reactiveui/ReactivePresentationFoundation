# KeyboardInputProviderAcquireFocus event validation — 19 October 2026

Status: **bounded accepted** for the passive managed payload and typed dispatch contract on exact technical commit `28883ef67e56bc33f1eee9d554c4948f6fbd44fb`. The [consumer guide](../../keyboard-input-provider-acquire-focus-event.md) describes the public behavior and platform boundary.

## Exact integrated domain

The technical commit adds exactly nine repository paths to parent `b13c01165c98f950bd32c3c7875e337170e702c7`. The documentation follow-up does not alter them:

| Path | SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/KeyboardInputProviderAcquireFocusEventArgs.cs` | `b058656d8d13816f2dcf66a604a73d7bbad1adcb56c3e064c84dec00da514bfd` |
| `src/RPF.PresentationCore/KeyboardInputProviderAcquireFocusEventHandler.cs` | `a24c75a7c9645aad8a820a9b6bbdf7cf611a9dc559ef97bf3ba9781bc5028d70` |
| `validation/KeyboardInputProviderAcquireFocusParityV3996/FocusedTests/FocusedTests.csproj` | `fd1ec0d1bacbb249a76485dcb4666da5646939b77e5e06b9bbd4610c9a7c4567` |
| `validation/KeyboardInputProviderAcquireFocusParityV3996/FocusedTests/KeyboardInputProviderAcquireFocusTests.cs` | `2709d7e0df1ec9ab4f32b77711f04f340c8e06cd0a3863fbcf9f4ff3d515fc49` |
| `validation/KeyboardInputProviderAcquireFocusParityV3996/README.md` | `ed25b2b021c723d8e652f5cc264210fd5f3822ac3abc0086ac9835fb5694c5bf` |
| `validation/KeyboardInputProviderAcquireFocusParityV3996/records/closure.json` | `361bf10c7541d7ffcf071dac8660e225d607061b8b9b7b2df26407c7ee3152ff` |
| `validation/KeyboardInputProviderAcquireFocusParityV3996/records/coverage.cobertura.xml.gz` | `61ec1787275a0446ee9feb0b1c5b3794b96dab507aa39218c2e9f6d9fcb475ea` |
| `validation/KeyboardInputProviderAcquireFocusParityV3996/records/metadata.json` | `389315ee236d49387a81d19c97fd2947092a7315af122cb0daf1a7f5814dec0b` |
| `validation/KeyboardInputProviderAcquireFocusParityV3996/records/package-validation.json` | `9420f1a777df61275ef3d840d53478d92dd8f55cfb3be78db8a91f1885d86ec9` |

The original 23-path packet also carried four executable caller projects and three evidence-tool projects. Integration omits those replaceable executables and tools after review. Both product sources, both focused-test files, and the three metadata/closure/package JSON receipts byte-match the original packet. The integrated technical README adds the reduction rationale and compressed-coverage path. Its deterministic gzip expands to the original 4,725,642-byte Cobertura XML with SHA-256 `c4582e9baffafb27ae318a26ad357da3e603c5ad85a7eb103ce73c9ddc3087af`.

## Contract and WPF authority

The payload is a public unsealed class directly derived from `KeyboardEventArgs`. Its public constructor takes `(KeyboardDevice keyboard, int timestamp, bool focusAcquired)`, its getter-only `FocusAcquired` property returns the stored Boolean, and its protected override takes `(Delegate genericHandler, object genericTarget)`. The runtime-selected private shape is one mutable Boolean `_focusAcquired` field. The delegate is public and sealed over `MulticastDelegate`, with the generated constructor plus `Invoke`, `BeginInvoke`, and `EndInvoke`. Reference positions are nullable-oblivious.

| Authority | SHA-256 |
| --- | --- |
| WPF 10.0.13 reference `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| WPF 10.0.13 runtime `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |

The selected public reference/runtime metadata agrees. Candidate public metadata equals the reference, complete selected-type candidate metadata equals the runtime, and constructor/getter/dispatch opcode sequences match the runtime exactly. The constructor forwards device and timestamp to the base, then stores the Boolean; the getter loads the field; dispatch casts the delegate, passes target and payload, and calls the typed handler.

## Retained builds, behavior, and coverage

| Gate | Retained result |
| --- | --- |
| Strict owner Release builds | `net8.0`, `net9.0`, `net10.0`, and `net11.0` pass with 0 warnings and 0 errors |
| Focused behavior and shape | 7/7 pass |
| Selected product coverage | 14/14 executable lines; 0/0 executable branches |
| Payload source | all selected executable lines covered |
| Delegate source | no sequence points or executable branches |

The seven executions cover both Boolean states, the full signed timestamp boundary set, device identity through both inherited getters, routed-event base defaults, inherited null-device validation and its `inputDevice` parameter name, exact type/member/field/nullability shape, and protected dispatch through a derived probe. Dispatch checks sender and payload identity, multicast order, null-sender forwarding, handler-exception identity, the wrong-delegate cast failure, and null-handler invocation failure.

All 13 contract mutations were rejected:

| # | Mutated contract leaf |
| ---: | --- |
| 1 | payload type name |
| 2 | payload type flags |
| 3 | payload base type |
| 4 | private field name |
| 5 | private field type |
| 6 | constructor parameter name |
| 7 | constructor parameter order |
| 8 | property name |
| 9 | dispatch visibility |
| 10 | dispatch parameter type |
| 11 | delegate base type |
| 12 | delegate `Invoke` payload type |
| 13 | removal of delegate `BeginInvoke` |

## Consumers and package

Source consumers passed on all four target frameworks. An ordinary caller compiled only against the official WPF 10.0.13 reference owner and then ran against the candidate, preserving device/timestamp/result values plus sender and payload identity. Extracted-package consumers also passed on all four targets.

The validated `RPF.PresentationCore.0.1.0-preview.0.848.nupkg` had SHA-256 `8da9a2de7cac9afe68990cb546ab0c0c58c63c0df154eef4b7a99ae452c21bab`. Its four selected assets contain both types and byte-match their strict-build assemblies:

| TFM | `PresentationCore.dll` SHA-256 |
| --- | --- |
| `net8.0` | `2bafe0f861ef7656ff83027f66da64d5e4d24942516d144e125f3a028fa43c82` |
| `net9.0` | `0f97fb5cd6504aa6fb893c75a951e3e2c84027a5f01f4b6926a82e90bf309a71` |
| `net10.0` | `fabc2b7e93031ae8d95b34860a17caffa3f28a7da8bf4f27da0eb3f9074c9c5b` |
| `net11.0` | `916061638ac1327bacd010cef2347f1a7f7d4315eb61e490882445e6f77c1277` |

The package binary and caller executables are intentionally omitted from the repository; the retained package and closure receipts preserve their hashes and outcomes.

## Packet review and exact-current composition

The original 4,913,221-byte patch has SHA-256 `41e5e07a80e2c64da1b76a3c11a538bdba225af628f6b5d9df428da09c9842c0`. Its 211,888-byte archive has SHA-256 `5b349688059cedc78c3dbb0d3202d6261a072cc70638b15deda3646affb36a4b`. Independent review verified 23 safe regular, case-unique paths; clean application to exact original base `24dea60c73b7a6fd519a875f875f30ef1ccf6428`; and byte equality between every archived member and its patch postimage.

The successor interval from `24dea60c` through technical parent `b13c0116` adds the advanced UserControl sample and custom attached-property compiler work without intersecting the nine admitted technical paths. Root then committed only those nine paths at `28883ef6`. The documentation overlay is guarded to that exact commit and changes six paths: this dossier, the consumer guide, and one additive navigation entry in each of the root README, consumer index, API parity worklist, and `RPF.PresentationCore` README. Its preservation ledger rehashes all nine technical paths. The exact path guard ensures every other base path remains unchanged; the merged navigation postimages retain the existing EditableCollectionView and StylusPoint entries.

## Platform boundary

The evidence establishes the selected managed carrier and delegate on RPF's four target frameworks, exact WPF 10.0.13 metadata and opcode shape, direct construction and dispatch behavior, consumer binding, and package delivery. It does not establish an input-provider implementation, focus acquisition or transfer, an event registration or producer, keyboard/window/dispatcher integration, a native backend, operating-system behavior, genuine Windows WPF event execution, or whole-WPF parity.
