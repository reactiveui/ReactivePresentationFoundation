# CalendarDateChangedEventArgs validation — 19 October 2026

Status: **BOUNDED ACCEPT** the passive `System.Windows.Controls.CalendarDateChangedEventArgs` carrier on exact technical successor `165432794b4c664107bc96f2f4bae8ed197c8478`. This record accompanies the [consumer guide](../../calendar-date-changed-event-args.md) and does not widen the accepted implementation scope.

## Decision and scope

The implementation adds the WPF 10.0.13 carrier to its physical owner, `PresentationFramework.dll`. The public, concrete, unsealed, nongeneric class derives directly from `RoutedEventArgs`. It declares two public `DateTime?` getters backed by private auto-property setters and compiler-generated private fields. Its only constructor is internal and takes `(DateTime? removedDate, DateTime? addedDate)`.

Construction writes `RemovedDate` before `AddedDate` and preserves both inputs without validation or transformation. Each input may independently be null. The inherited `RoutedEvent` and `Source` remain null. The class declares no event and RPF supplies no `Calendar` control path, `DisplayDateChanged` event, or other Calendar event producer.

The frozen machine-readable API worklists retain their dated absent row and counts. They are historical inputs and were not regenerated for this bounded acceptance.

## Sealed technical input

The reviewed technical packet is based on exact commit `24dea60c73b7a6fd519a875f875f30ef1ccf6428`. Its candidate commit is `ebdd6c67e24fe8e5ceeed65c1f994bbd912cef0f`; the fresh-index application and candidate commit both produce tree `eaf9b20c554c892b78d86476700af0b10f993b29`.

| Input | SHA-256 |
| --- | --- |
| `calendar-date-changed-v3995.patch` | `0153b1d0eb9c7bb9b4ac84f8795ee9159704aab6f97f3e5cea94aa495e392e97` |
| `manifest.json` | `0772755b92a3b92d3eb6923e4b4004a07f14b217d365ececf3bbd8f9e6b466c7` |
| `applied-tree.txt` | `83daba6760f767b1489e6152f769e567bd293c2de0932a1429458438b26d88e0` |

The packet contains ten intended additions: the product source, repository test, seven retained authority/guidance files, and the changed-line selector. Its fresh-index exact-base application passes, every status is an addition, and no existing base path is modified or removed. A preservation guard reports identical 689-entry inventories and SHA-256 `98e8c0f972aa6009a9f936f0f08e58567b90931ab4028d29cb76151fe3a47713` for paths matching `hwnd`, `dashboard`, or `triage` before and after the technical overlay.

## WPF 10.0.13 authority

The pinned implementation source is dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. The retained complete source file has SHA-256 `b2217d454399f0f66e533f844303dffceba4c7e595ce7343563452bf11c2138f`.

| Authority | SHA-256 |
| --- | --- |
| `Microsoft.WindowsDesktop.App.Ref` 10.0.13 package | `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` |
| Reference `PresentationFramework.dll` | `bc08e2cdc2396a5ba481c77184c529c201e6d234de4d7b5773241a61cf1a02a8` |
| `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 package | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Runtime `PresentationFramework.dll` | `c6950a0d6addfb7a365c11fe0aa82a4677043a263102f1779aa9be8fd3624019` |

Reference metadata establishes the four public rows: two `Nullable<DateTime>` properties and their public getters, with no public constructor. The generated reference C# contains an internal parameterless body-free placeholder; it is not implementation authority. Pinned source and runtime metadata instead establish the single two-parameter internal constructor, private setters, compiler-generated backing fields, and Removed-then-Added assignment order.

## Results

| Gate | Result |
| --- | --- |
| Owner Release builds | `net8.0`, `net9.0`, `net10.0`, and `net11.0` pass with 0 warnings and 0 errors |
| Changed production strict analyzers | All four targets pass with 0 warnings and 0 errors |
| Changed test strict analyzers | All four targets pass with 0 warnings and 0 errors |
| Focused execution | 7/7 pass on each target; 28/28 total, no failures or skips |
| Repository focused replay | 7/7 pass on `net10.0` |
| Whole changed production file | 4/4 executable lines; Cobertura line rate and branch rate are both 1.0, with no conditional branch points |
| Runtime shape and IL | Candidate and official runtime type decompilations are byte-identical; digest `bbb9d1da2c0274121a9898d6f26823cf2ec271a9be6f069cd152ef99a1b792fc` |
| Callers | Official-reference, source-project, and extracted-package callers compile or replay and pass against the exact candidate/package |
| Package | `RPF.PresentationFramework.0.1.0-preview.0.849.nupkg` contains the four target assets and has SHA-256 `3817bcfbb60decb105a060153e00f0c0ef68f2f2558dd226818fb8bf6b4db3ae` |
| Package binding | The packed `net10.0` `PresentationFramework.dll` byte-matches the owner output at SHA-256 `dd9827e6beff4d40709431f6ec686da46ac7bc5aafb11402a40700e6d74f948e` |
| Retained guidance | Every file named by `validation/CalendarDateChangedEventArgsParityV3995/Guidance/SHA256SUMS.txt` verifies |

The seven focused cases comprise all four null/value input combinations, reflected private-setter independence, exact runtime-shape metadata, and constructor assignment-order IL. The source and package callers invoke the internal constructor through reflection and read the ordinary public getters. The official-reference actor compiles those getters against the genuine 10.0.13 reference assembly, then binds to the candidate with the canonical `PresentationFramework, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35` identity.

## Full-graph analyzer HOLD

The full product analyzer graph is **HOLD**. The retained exact-`24dea60c` graph reports 672 pre-existing analyzer errors across unrelated dependency sources. This result does not contradict the accepted scoped analyzer gates: the exact changed production source and exact changed test source each pass strict analyzers with zero warnings and zero errors on `net8.0`, `net9.0`, `net10.0`, and `net11.0`.

Ordinary owner builds pass on all four targets. No waiver converts the 672-error full graph into a pass, and this dossier does not claim one.

## Exact-current composition

The documentation follow-up is sealed against exact technical successor `165432794b4c664107bc96f2f4bae8ed197c8478`, whose exact parent is `9c0ab5a26890a1dcc30b62185dd61185088716cf`. The interval after the reviewed `24dea60c` base contains the later UserControl lab, attached-property compiler, and keyboard-focus technical and documentation cohorts. The successor preserves those cohorts and adds exactly the ten reviewed CalendarDateChanged technical paths; their content is byte-identical to the original reviewed technical packet.

The documentation patch is guarded by the exact successor base and by preimage hashes for all four modified navigation files. It changes only this guide, this dossier, and those four additive navigation files. The three shared navigation files retain the keyboard-focus entry, and every path outside the six-path documentation scope remains byte-identical to the successor, including all ten CalendarDateChanged technical paths.

## Acceptance boundary

This acceptance covers the carrier's physical owner, public and private shape, direct nullable date storage, private setters, constructor order, inherited null routed-event state, four-target managed execution, scoped analyzers, whole-file coverage, runtime decompilation, callers, and package delivery.

It does not establish a `Calendar` control, a `DisplayDateChanged` or other Calendar event producer, event registration or dispatch, calendar selection behavior, date validation, chronology rules, time-zone conversion, UI rendering, native integration, official Windows execution, a clean full product analyzer graph, or complete WPF parity.
