# Print-system property-change event data validation — 19 October 2026

Status: **ACCEPT** the bounded passive `System.Printing.PrintSystemObjectPropertyChangedEventArgs` contract on exact integration base `e055c5df1305aa92fb15a9701aaf144e39ca0e14`. This dossier accompanies the [consumer guide](../../print-system-object-property-changed-event-args.md) and preserves the accepted input-language payload, `DisableDpiAwarenessAttribute`, `HwndSourceParameters`, and current dashboard-report triage documentation already present on that base.

## Accepted contract

The type is a public, unsealed, nongeneric `EventArgs` subclass physically owned by strong-named `System.Printing, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35`. It directly implements `IDisposable`. Its public `(string eventName)` constructor stores the exact nullable-oblivious reference in the canonical mutable private field `propertyName`; the public getter-only, nonvirtual `PropertyName` property returns it.

The parameterless public `Dispose()` is the final virtual `IDisposable` slot. It calls the protected virtual `Dispose(bool A_0)` with `true`, then `GC.SuppressFinalize(this)` and `GC.KeepAlive(this)`. The portable base `Dispose(bool)` body is empty, so the base carrier releases no resource, does not clear the property name, and accepts repeated calls. Derived overrides remain observable on every public disposal call.

This distinction is part of the acceptance boundary: the `IDisposable` API and public call path are present, while the canonical portable base hook is a no-op. The official C++/CLI runtime additionally has a private empty destructor and a runtime-only false-path finalization call that are absent from the official reference contract and are not reproduced as public or protected API.

## WPF 10.0.13 authority

The reviewed packet pins dotnet/wpf release `v10.0.13` at commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. Its retained source excerpts cover the C++/CLI declaration and implementation and the generated public reference declaration.

| Authority | Exact asset | SHA-256 |
| --- | --- | --- |
| Official reference | Microsoft.WindowsDesktop.App.Ref 10.0.13 `ref/net10.0/System.Printing.dll` | `900ccf8ed04f6b0e492a1317b7917a9c59506509e23b80aa45e711b5502696fa` |
| Official runtime package | Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Official runtime | `runtimes/win-x64/lib/net10.0/System.Printing.dll` | `baec1c6144c22e1caf67143530ee637aa85a87e6922a6d868e61393f211a679f` |
| Candidate product source | `PrintSystemObjectPropertyChangedEventArgs.cs` | `c9ad4aa64e1b0c3108955eb559db5c693a3c3157879b96b2c9866d30e18b0cfc` |

The reference assembly supplies public and protected declaration authority. Exact selected candidate/reference metadata is raw- and semantic-equal across 112 leaves, including ownership, type and member flags, virtual slots, parameter names, custom attributes, and nullable encodings. Five coherent metadata mutations are rejected.

The runtime assembly supplies observable private-storage and body guidance. Candidate IL preserves exact-reference storage and retrieval plus the three-call public disposal sequence. The candidate deliberately follows the reference metadata where the C++/CLI runtime differs: it has the reference's public `newslot` flag, no runtime-only marshal descriptor, and no private destructor. Its protected portable hook is an empty body.

## Reviewed technical results

Private technical commit `a97492c5b27bcb9c863ef4e4822ef60d8c8a3fe6` has exact parent `7ca8aa2d2d8c2c3be54b4fcb2f38671e2e1a9c96` and tree `2862e23413a4897f4846f6c8a9483d28f812f2fa`. The supplied deterministic gzip patch has SHA-256 `31a973da852c8401aa32f4bb4871324126091804f82295652dbff9dec72a1a44` and expands to 68,389 bytes with SHA-256 `73745824b28ae776cced781a6aedbac0e3c22f73d80dc9fe66ecf4765783d3c5`. Its manifest has SHA-256 `aebe4687fe07afdd5e18253a3bb84d6d310a1c307b9811c2c652ddf26d9a530a`.

Independent review matched all 34 manifest paths to both the patch and private commit, reproduced the exact technical tree from the exact base, checked safe relative paths and case uniqueness, and verified all 19 internal `records/SHA256SUMS` rows. The packet's metadata, IL, coverage, package, mutation, and verification receipts parse and agree with the prose results below.

| Gate | Retained result |
| --- | --- |
| Strict focused build | 0 warnings, 0 errors on `net10.0` |
| Focused tests | 5/5 passed |
| Source callers | passed on `net8.0`, `net9.0`, `net10.0`, and `net11.0` |
| Genuine-reference caller | compiled against the official 10.0.13 reference and passed against the candidate |
| Package-only callers | passed on all four targets |
| Selected metadata | raw equal, semantic equal, 112 rejected leaf mutations |
| Whole product source coverage | 9/9 executable lines, 100%; 0/0 branches, N/A |
| Production mutation controls | wrong payload storage, `Dispose(false)`, and missing `GC.KeepAlive` each rejected |

The deterministic package `RPF.System.Printing/10.0.13-passive3988` has nupkg SHA-256 `10c4ff52d1570ad05e74854c791cfc74139ddf94de0829202ab5bb38142e40a9`, size 69,231 bytes, and `System.Printing.dll` assets for all four targets. A package-only caller passed for each target. These are retained technical results; the special-version package itself is not delivered by this documentation composition.

## Delivered subset

The original technical packet contains 34 changed paths. This combined payload retains 26 technical paths and adds five documentation/navigation paths. It keeps the two product paths, the localized focused-test prerequisites, the three authority excerpts, the technical README, and all 16 static record files.

| Retained technical group | Paths |
| --- | ---: |
| Product source and project | 2 |
| Localized build props, focused test source/project, and coverage selector | 4 |
| Authority guidance excerpts | 3 |
| Technical README | 1 |
| Static records, including their checksum ledger | 16 |

The eight omitted paths are the executable `GenuineCaller`, `GenuineHost`, `PackageCaller`, and `SourceCaller` source/project fixtures. Their reviewed results remain recorded above and in the static receipts. Omitting them prevents uncovered evidence executables from becoming committed repository payload while retaining the focused contract test and its 100% product-source coverage gate.

The retained technical source hashes remain byte-identical to the reviewed commit:

| Path | SHA-256 |
| --- | --- |
| `src/RPF.System.Printing/PrintSystemObjectPropertyChangedEventArgs.cs` | `c9ad4aa64e1b0c3108955eb559db5c693a3c3157879b96b2c9866d30e18b0cfc` |
| `src/RPF.System.Printing/RPF.System.Printing.csproj` | `b6d5c8db2dd76b951212820c8dd7ac8e87767810427f84361d4997c88b458896` |
| `validation/PrintSystemObjectPropertyChangedEventArgsParityV3988/FocusedTests/Contracts.cs` | `fa527102cd8d9c6941702d8259d81bb4fc3c1be81a051a5ee6b561769c9cf361` |
| `validation/PrintSystemObjectPropertyChangedEventArgsParityV3988/FocusedTests/FocusedTests.csproj` | `ad90f8bcadb99df4808178d9833f0f6814a0537d86ce21b7143c87e3fa19ebd1` |

## Guarded current-base composition

The combined packet is an exact-base patch and archive. Its apply guard verifies the base commit and tree, complete packet seal, patch hash, safe case-unique path set, exact preimages or absence, postimage hashes, and temporary-index result tree before touching the worktree. It rejects dirty selected paths, symlink traversal, a wrong base, or any manifest mismatch. Application creates no commit and stages nothing in the real index.

The successor composition advances the original exact base from `7ca8aa2d2d8c2c3be54b4fcb2f38671e2e1a9c96` to `e055c5df1305aa92fb15a9701aaf144e39ca0e14`. That range adds the accepted `HwndSourceParameters` slice across eleven product, test, documentation, and navigation paths, followed by `validation/DashboardReportTriageV3991/README.md`. The three `HwndSourceParameters` navigation overlaps are merged with this slice; its other eight paths and the dashboard-triage README remain byte-identical to the new base.

The documentation is composed from exact committed base bytes. Local-link validation covers every relative link in the five changed Markdown files, including fragments and exact path case. Navigation occurrence checks require the input-language, Disable-DPI, and `HwndSourceParameters` entries to remain present while the new guide and dossier are linked from the root README, consumer index, and current worklist. The frozen machine-readable worklists remain historical and are not regenerated.

A fresh composed-postimage run used the repository-pinned .NET SDK `11.0.100-rc.2.26504.105` and the retained strict focused project on `net10.0`. The build completed with zero warnings and errors, and all 5 tests passed with zero failures and zero skips. Documentation composition changed no product, project, test, or build-prerequisite byte from the reviewed retained subset.

## Acceptance boundary

This evidence accepts one passive event-data class, its nullable-oblivious name storage, its `IDisposable` surface and virtual call path, package delivery, and bounded direct consumer behavior. The type declares no event. RPF supplies no `PrintSystemObject` notification producer, listener registration, printer discovery, queue or job monitoring, spooler or driver integration, interop callback, native printing operation, Windows execution result, or complete `System.Printing` compatibility through this slice.

The retained [technical fixture](../../../validation/PrintSystemObjectPropertyChangedEventArgsParityV3988/README.md) contains the focused tests and static evidence reviewed here.
