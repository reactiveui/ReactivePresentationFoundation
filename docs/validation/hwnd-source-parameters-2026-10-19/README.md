# HwndSourceParameters validation dossier — 2026-10-19

## Accepted scope

This record accepts the passive public `System.Windows.Interop.HwndSourceParameters` struct in physical `PresentationCore`, using the repository's existing generated `HwndSourceHook`. It covers managed construction, defaults, mutation, delegate storage and direct invocation, equality, public metadata, package delivery, and the exact-base replay described below.

The accepted product source is [`HwndSourceParameters.cs`](../../../src/RPF.PresentationCore/HwndSourceParameters.cs). The focused repository tests are [`HwndSourceParametersTests.cs`](../../../tests/RPF.Presentation.Tests/HwndSourceParametersTests.cs), and the retained focused project is [`FocusedTests.csproj`](../../../validation/HwndSourceParametersParityV3978/FocusedTests/FocusedTests.csproj). The [consumer guide](../../hwnd-source-parameters.md) describes the usable contract and platform boundary.

## Authority and ownership

The pinned authority is dotnet/wpf tag `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

| Authority | SHA-256 |
| --- | --- |
| `PresentationCore/System/Windows/InterOp/HwndSourceParameters.cs` | `c7a5ea91346186683eaca1ee718ab5a3a0a78bb6aa1bd281050d80c7c435bd24` |
| `PresentationCore/System/Windows/InterOp/HwndSourceHook.cs` | `9e6ba1a8e4bbccbcb210bc6b0856a1b7cc0f46c1b2e7775f49084db67047a308` |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| Retained WPF 10.0.13 runtime `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |

Independent review resolved `v10.0.13` to the pinned commit through the upstream Git tag, fetched both source files from that commit, reproduced both recorded SHA-256 values, and compared the fetched bytes with the retained authority copies. The source comparisons were exact.

`HwndSourceHook` was already emitted for `RPF.PresentationCore` by `schema/browser-core-api.cs.template` at the exact base. The technical overlay adds no delegate source and creates no duplicate type. `HwndSourceParameters` uses the existing delegate identity.

Genuine WPF reads two unset values through mutable owners: `Keyboard.DefaultRestoreFocusMode` and `HwndSource.DefaultAcquireHwndFocusInMenuMode`. RPF has neither mutable default surface and supplies no `HwndSource`. The candidate returns the canonical effective defaults, `RestoreFocusMode.Auto` and `true`, directly. This is a deliberate portable boundary; no mutable global owner or native window object is introduced.

## Retained technical results

The sealed technical packet records:

| Gate | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | ---: | ---: | ---: | ---: |
| Strict `RPF.PresentationCore` Release build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Strict focused Release build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Focused runtime tests | 5/5 | 5/5 | 5/5 | 5/5 |
| Fresh package-only consumer | pass | pass | pass | pass |

The five focused tests cover zero and named-constructor defaults; unrestricted geometry and style mutation; passive flags and hook invocation; derived and explicit input-root behavior; and equality membership. Equality mutation checks exercise every participating field and confirm that the four canonical exclusions remain outside typed equality. The wrong-type `Equals(object)` cast behavior is also executed.

Whole-file coverage for `HwndSourceParameters.cs` is 100% line and 100% branch (`line-rate="1"`, `branch-rate="1"`). Public runtime metadata matches WPF 10.0.13 exactly. Public reference metadata also matches after normalizing the reference stub's `StructLayout.Size=1` projection. Both retained diff files are empty. Negative controls reject a missing candidate and detect a one-token metadata mutation.

The ordinary `RPF.PresentationCore` package contains `PresentationCore.dll` for all four framework targets. For each target, the packaged assembly byte-matches the strict candidate used by the technical checks:

| Target | Candidate/package SHA-256 |
| --- | --- |
| `net8.0` | `03956946a11d6e8c122024206c9df850387bbb2e1487c8208c5cf8329664fe65` |
| `net9.0` | `6b5d3b8d19e003a584e874b99310a4a8f5ebd0c98c040216efab97abe6a3365c` |
| `net10.0` | `d021769542557d06b3e06afa34d084f79d50fd5f11f46d7776c422ca202f7a0b` |
| `net11.0` | `dc869561cb86a7d71cbb3f492534c90a8d6bc986eabfd7d723fb38e38134db8d` |

The reviewed packet retains logs, metadata profiles, source authorities, package inventory, and summaries, all covered by its seal. The original packet SHA-256 is `3b4c53fe5a1024f60e6c16b633f7da1d0b4310211c5697aa825ac1ce4250d64a`; independent review reproduced it and verified every sealed member and every postimage in the five-path technical archive.

## Exact-base combined replay

The technical and documentation overlay is pinned to exact base `7ca8aa2d2d8c2c3be54b4fcb2f38671e2e1a9c96`. The four modified navigation preimages and seven absent paths are recorded separately from the postimage manifest. The guard requires the exact Git base, an otherwise clean checkout, matching tracked preimage hashes, absent new paths, safe relative paths, unique case-folded names, a valid sealed archive, and `git apply --check` before mutation.

Independent replay applies the combined patch in a detached clean worktree at the exact base, confirms that the technical source, tests, focused project, guide, dossier, and four navigation edits match the archive postimages, and verifies that reverting the patch returns a clean exact-base checkout. A wrong-base check is rejected before apply. The generated patch and archive use sorted paths and fixed archive ownership, permissions, and timestamps; a second generation produces identical hashes.

All local Markdown destinations, heading fragments, and path case in the eleven postimages were checked against the exact-base tree plus overlay. The existing InputLanguage and DisableDpiAwareness navigation entries remain present and unchanged.

The technical packet includes standalone source/reference/package consumer actors as review evidence. Those executable evidence fixtures are not added to the repository or combined overlay because the retained packet does not establish at least 98% whole-file coverage for them. Their independently reviewed pass results remain recorded above. The retained focused project links the repository test source and remains part of the technical overlay.

## Acceptance boundary

This slice accepts a cross-platform managed value contract. It does not supply or validate `HwndSource`, an HWND or other native window, window-class registration, style application, parent-handle validity, message-loop integration, hook installation, operating-system message delivery, non-client sizing, transparency, native focus restoration, menu-mode focus, input-root preprocessing, or Windows execution. No result here establishes an equivalent native-window feature on Linux or macOS.

Historical machine-generated API inventories remain frozen snapshots and are not regenerated by this documentation follow-up. This bounded result does not certify complete WPF interop or PresentationCore parity.
