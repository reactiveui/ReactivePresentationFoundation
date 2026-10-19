# GetPageCompletedEventArgs validation dossier — 2026-10-19

## Accepted scope

This record accepts the passive public `System.Windows.Documents.GetPageCompletedEventArgs` class and `GetPageCompletedEventHandler` delegate in physical `PresentationCore`. It covers exact page and state storage, unrestricted signed page numbers, the inherited error/cancellation gate on both result getters, derivation, ordinary multicast delegate behavior, public and private shape, callers, package delivery, and the exact-base composition described below.

The accepted product source is [`GetPageCompletedEventArgs.cs`](../../../src/RPF.PresentationCore/Documents/GetPageCompletedEventArgs.cs). The integrated tests are [`GetPageCompletedEventArgsTests.cs`](../../../tests/RPF.Presentation.Tests/GetPageCompletedEventArgsTests.cs), and the reusable focused project is [`FocusedTests.csproj`](../../../validation/GetPageCompletedContractParity/FocusedTests/FocusedTests.csproj). The [consumer guide](../../get-page-completed-event-args.md) describes the usable contract and its producer boundary.

## Authority and physical ownership

The retained technical packet pins dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

| Authority | SHA-256 |
| --- | --- |
| WPF `PresentationCore/System/Windows/Documents/GetPageCompletedEventArgs.cs` | `1f5ef362fbd4cd97468a743d4111a014e0f9aa252f0af3374c7cc3a407220f66` |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| Retained WPF 10.0.13 runtime `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |
| Compared candidate `PresentationCore.dll` | `40602846d8384574e23086e42ae1f86b801f6a285a1ba522f38d03e9cd1e29ff` |

The selected types resolve to `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The retained comparison reports exact public-contract equality and exact runtime private-shape and managed-IL equality. All 13 negative metadata controls were rejected.

The carrier is public and unsealed, derives from `AsyncCompletedEventArgs`, declares exactly two private readonly fields, one public five-argument constructor, and two public getter-only properties. The handler is a public sealed `MulticastDelegate` with the canonical constructor, `Invoke`, `BeginInvoke`, and `EndInvoke` metadata. Nullable-oblivious declarations and explicit getters preserve the canonical emitted shape.

## Retained technical results

The sealed technical run records the following matrix:

| Gate | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | ---: | ---: | ---: | ---: |
| Strict `RPF.PresentationCore` Release build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Focused runtime tests | 5/5 | 5/5 | 5/5 | 5/5 |
| Source-project caller build/run | 0 warnings, 0 errors; pass | 0 warnings, 0 errors; pass | 0 warnings, 0 errors; pass | 0 warnings, 0 errors; pass |
| Fresh package-only caller build/run | 0 warnings, 0 errors; pass | 0 warnings, 0 errors; pass | 0 warnings, 0 errors; pass | 0 warnings, 0 errors; pass |

The unchanged genuine-reference caller compiled with zero warnings and errors against Microsoft.WindowsDesktop.App.Ref 10.0.13 for `net10.0`, then passed through the retained candidate host. The five focused tests cover successful page/state identity and signed boundary values; the full error/cancellation precedence matrix on both getters with repeated reads; separate and derived instance ownership; delegate argument identity, multicast order, and removal; and exact declared carrier/delegate metadata.

Selected whole-production-file coverage is 8/8 executable lines (100%). The source has zero executable branch points, so branch coverage is N/A rather than a numeric parity claim. The retained Cobertura report also contains two harness lines; those are excluded from the production denominator.

The earlier documentation replay rebuilt the focused project from exact base `ee3bcf21` plus the accepted technical and documentation overlay in `Release/net10.0`, with CI determinism, warnings-as-errors, serial MSBuild, and shared compilation disabled. The build completed with zero warnings and zero errors, and the composed product passed 5/5 focused tests with no failures or skips.

At `a5eabbff`, root's strict `Release/net10.0` replay exposed `CS0246` at `GetPageCompletedEventArgsTests.cs:262`. Commit `c8222ecba1b884705d6b46f7fdc7768019486dbe` had changed two test references from the fully qualified `System.ComponentModel.AsyncCompletedEventArgs` spelling to the repository's shorter global-import spelling `AsyncCompletedEventArgs`; the main test project supplied that import, but the reusable focused project that links the same source did not. Repair commit `6c3921ee4e546acb8914149ce6c6a315895c32b5` adds `<Using Include="System.ComponentModel" />` to the focused project. Root then replayed that exact repaired head with CI determinism, warnings-as-errors, serial MSBuild, and shared compilation disabled: the build completed with zero warnings and zero errors, and all 5 focused tests passed with no failures or skips.

The product source remains byte-identical to the reviewed technical commit, the integrated test byte-matches `c8222ecb`, and the focused project byte-matches repair commit `6c3921ee`. All three remain unchanged at exact current head `7c3a3e6c`; the documentation overlay leaves them untouched, and their exact hashes and provenance are recorded in the packet guard.

## Caller and package delivery

The source-project caller exercises ordinary construction, successful reads, typed invocation, error gating, cancellation gating, and physical assembly ownership on all four targets. The genuine-reference caller proves that unchanged source compiles against the official 10.0.13 contract and runs against the candidate closure. The fresh package-only caller restores into an isolated package cache, verifies its resolver ledger, and passes on all four targets with candidate version `0.1.0-preview.0.845`.

The retained package graph is:

| Package | SHA-256 |
| --- | --- |
| `RPF.PresentationCore.0.1.0-preview.0.845.nupkg` | `a8acea9b3a915f02e35326a60f3babf40cb3034d27d8c2443ac4567eb1d8307c` |
| `RPF.Core.0.1.0-preview.0.845.nupkg` | `6e5d530c8e1471f1b82aaf034f25d5536e922402054252535fed663e45b43bc1` |
| `RPF.WindowsBase.Canonical.0.1.0-preview.0.845.nupkg` | `512a86498452d755a06f77ea0510622d1ecced5f4aa4ee289471f6691236d0ac` |
| `RPF.Input.Manipulations.0.1.0-preview.0.845.nupkg` | `0c28ccf7d330f0a9f199748f434dba330d5056f728d1dbd4b33002236a598434` |
| `RPF.System.Xaml.0.1.0-preview.0.845.nupkg` | `40158c1cc0f9258c7e52c502534f2ac539be9506f1e6af7fb787d7fcb49dd815` |

## Technical packet and current-base composition

The predecessor technical archive is `get-page-completed-exact-5fca-v3986-technical.tar.gz`, SHA-256 `4563fb3b0c4eac663168ada412b73ba3294344752ea708be5b04c3535eb42851`, pinned to exact base `5fca140b2430f5142d686670d0815ed71e005f68`. Independent review reproduced the archive hash, verified its member manifest, and confirmed the three intended repository postimages byte-for-byte: the product source, integrated test source, and focused project linked above.

The technical archive also retains source, genuine-reference, package, and host caller projects; shared caller sources; and a coverage settings file. Those transient executables and settings generated the evidence summarized here and are deliberately excluded from the repository. The focused project remains because it directly links the integrated test source and provides the reusable four-target entry point.

Technical commit `3c5d5a20f5794a9afbc175b4b6c0be0e8092f57a` is already present in exact current base `7c3a3e6c8da0ced109f8b25d04e458509d2fdad8` and changes exactly the three technical paths linked above. The current product source still byte-matches that commit; the integrated test carries the two qualification-shortening edits from `c8222ecb`, and the focused project carries the required import from `6c3921ee`. This documentation-only overlay changes six Markdown navigation/guide paths and leaves all three current technical files byte-identical to `7c3a3e6c`. Its guard requires the exact Git head, a clean checkout, matching tracked preimages, absence of both new documentation paths, an exact overlay path set, safe unique case-folded paths, matching postimages, and successful forward and reverse apply checks. A wrong-base control must fail before mutation.

The base contains the keyboard focus-acquisition, Calendar date-change, plural printing property-change, source-writing MultiBinding, RoutedCommand analyzer-isolation, PropertyDataChanged, both successor control/shape waves, the focused-project import repair, and the later Track cohort and compatibility-ledger refresh. All 23 paths added or changed from `f1747b89` through `a5eabbff`, all 13 paths added or changed through `6c3921ee`, and all three paths added or changed through exact current base `7c3a3e6c` remain byte-identical to that base; every other path outside this six-path documentation overlay is unchanged as well. The four shared navigation files retain their current cohort text and receive additions only for this contract. Local Markdown destinations, heading fragments, and path case are checked against the composed tree. The packet uses sorted paths, fixed archive metadata, and deterministic generation, and a second generation must reproduce both patch and archive hashes.

Historical machine-generated API inventories remain frozen snapshots and are not regenerated by this follow-up.

## Acceptance boundary

This slice accepts a passive managed event-data class and typed delegate. It supplies no `DocumentPaginator`, asynchronous page request, `GetPageCompleted` event producer, request queue, cancellation producer, page generator, cache, pagination invalidation, layout engine, dispatcher integration, print pipeline, native document behavior, or Windows execution evidence. Genuine Windows runtime execution remains on HOLD.
