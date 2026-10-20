# HwndDpiChangedEventArgs validation dossier — 2026-10-20

## Accepted scope

This record accepts the passive public `System.Windows.HwndDpiChangedEventArgs` class and `HwndDpiChangedEventHandler` delegate in physical `PresentationCore`. It covers the two internal construction paths, exact old/new DPI and suggested-rectangle storage, inherited `HandledEventArgs` state, legacy raw-DPI and native `RECT` conversion, direct typed delegate invocation, exact declared public/protected metadata, source and package delivery, and the platform boundary below.

The accepted product source is [`HwndDpiChangedEventArgs.cs`](../../../src/RPF.PresentationCore/HwndDpiChangedEventArgs.cs). The reusable focused project is [`FocusedTests.csproj`](../../../validation/HwndDpiChangedEventArgsParityV4004/FocusedTests/FocusedTests.csproj), with cases in [`Contracts.cs`](../../../validation/HwndDpiChangedEventArgsParityV4004/FocusedTests/Contracts.cs). The [consumer guide](../../hwnd-dpi-changed-event-args.md) describes the usable contract. The companion [`manifest.json`](manifest.json) is the machine-readable acceptance ledger.

## Exact technical commit

This documentation follow-up is based on exact current technical commit `cac60baa86f79cbca19242785b76b05e9f490524`, tree `87ba91d5664d5e06f6ecc517119627acf1cc92c2`, whose parent is `6b0e329b77e716d429ba9f72ae3d9f26269593e3`. The commit adds exactly 33 paths: the product source and the 32-path `validation/HwndDpiChangedEventArgsParityV4004` packet. The documentation changes no product, test, caller, authority, coverage, package, or technical-record byte.

The product source SHA-256 is `3a59c95e5f418dbb670dd34ba321cfa3c1785a85eaba91f895575c6c3eba23da`. The retained technical manifest is [`records/SHA256SUMS`](../../../validation/HwndDpiChangedEventArgsParityV4004/records/SHA256SUMS); it rehashes all 32 technical packet entries plus the product source. The technical [`verification.json`](../../../validation/HwndDpiChangedEventArgsParityV4004/records/verification.json), [`authority.json`](../../../validation/HwndDpiChangedEventArgsParityV4004/records/authority.json), [`metadata-validation.json`](../../../validation/HwndDpiChangedEventArgsParityV4004/records/metadata-validation.json), [`runtime-profile.json`](../../../validation/HwndDpiChangedEventArgsParityV4004/records/runtime-profile.json), [`selected-lines-receipt.json`](../../../validation/HwndDpiChangedEventArgsParityV4004/records/selected-lines-receipt.json), and [`package-receipt.json`](../../../validation/HwndDpiChangedEventArgsParityV4004/records/package-receipt.json) remain unchanged.

## Authority and metadata

The retained authority pins dotnet/wpf release `v10.0.13`, commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`:

| Authority | SHA-256 | Identity detail |
| --- | --- | --- |
| Full WPF `DpiChangedEventArgs.cs` source | `2567c365f45eda977a48e8121f5dd950b89456455c2542a4a87082de373dcd36` | Retained by the earlier complete-source fixture |
| Selected source excerpt | `83288b6624341075fc8c83c8661565c5f1f899dc376277ca8107d08613e91b62` | Both HWND constructors, properties, and delegate |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` | MVID `bdcaeba9-f472-4daf-93fa-96278e75bfdb` |
| Microsoft.WindowsDesktop.App.Runtime.win-x64 10.0.13 `PresentationCore.dll` | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` | MVID `6cb5dedb-eea3-4832-9a08-c0225e9ff82f` |

Both selected types resolve to `PresentationCore, Version=10.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35`. The event-argument class is public, sealed, nongeneric, and derives directly from `System.ComponentModel.HandledEventArgs`. It declares public getter-only `OldDpi`, `NewDpi`, and `SuggestedRect` properties. The delegate returns `void` and takes nullable-oblivious `object sender` and `HwndDpiChangedEventArgs e` parameters.

The candidate matches every declared public/protected reference-metadata leaf, including nullable encodings: 130/130 scalar leaves for `HwndDpiChangedEventArgs` and 159/159 for `HwndDpiChangedEventHandler`. The reference assembly's internal parameterless constructor is a stub and is not treated as an implementation signature. The pinned WPF source and runtime establish the two real internal constructors:

- `[Obsolete] (double oldDpiX, double oldDpiY, double newDpiX, double newDpiY, IntPtr lParam)`;
- `(DpiScale oldDpi, DpiScale newDpi, Rect suggestedRect)`.

Both call `HandledEventArgs(false)`. The current constructor stores old DPI, new DPI, and suggested rectangle in that order. The legacy constructor divides all four raw DPI values by 96, reads signed `left`, `top`, `right`, and `bottom` values at successive four-byte pointer offsets, and constructs `Rect(left, top, right - left, bottom - top)`.

Private runtime shape is a recorded difference, not an exactness claim. WPF 10.0.13 uses three mutable compiler-generated backing fields and three private setters. RPF uses three private readonly fields and explicit getter-only properties. The retained profile accepts the accessible reference contract and selected behavior while reporting `privateShapeExact: false`.

## Retained technical results

| Gate | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | ---: | ---: | ---: | ---: |
| Strict `RPF.PresentationCore` owner build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Source-project caller | pass | pass | pass | pass |
| Package asset byte-matches strict actor | pass | pass | pass | pass |
| Isolated package caller | pass | pass | pass | pass |

The focused `net10.0` run passed 6/6 tests with zero failures and zero skips. The cases cover direct value preservation and independent inherited handled state; raw-DPI and native-rectangle conversion; value-copy getters; declared class, constructor, property, field, and delegate shape; canonical current-constructor storage order and getter reads; and typed delegate sender/payload identity.

Selected whole-production-file coverage passed at 17/17 executable lines (100%). The source contains zero executable branch points, so branch coverage is N/A. The Cobertura tool records a conventional rate of 1.0 for that empty denominator; this dossier does not reinterpret it as an executed branch result.

The genuine-reference caller compiled against Microsoft.WindowsDesktop.App.Ref 10.0.13 and passed when bound to the candidate. Four source-project callers passed, one on each supported target. Four isolated package callers passed on runtimes 8.0.31, 9.0.20, 10.0.13, and 11.0.0-rc.2.26504.105. The retained `RPF.PresentationCore.10.0.13-passive4004.nupkg` has SHA-256 `7cd14d3e87fb0df493c85ca52262ac41808507ca0ba4f9a733ddac7745d539bc`; each of its four `PresentationCore.dll` assets byte-matches the corresponding strict-build actor.

## Documentation and inventory policy

The documentation overlay adds the consumer guide, this dossier, and the machine-readable acceptance manifest, and adds one entry to each of the repository README, consumer navigation, compatibility worklist, and `RPF.PresentationCore` project README. The guide and every navigation entry preserve the passive-contract boundary and link back to this exact-current record.

The dated machine-generated API baselines and worklist JSON files remain frozen historical snapshots. They are not regenerated or silently rewritten by this follow-up. The prose compatibility worklist records the bounded acceptance and states that historical machine-readable snapshots remain unchanged.

## Acceptance boundary

This slice accepts managed event data, inherited handled state, one legacy pointer-to-value conversion, and a typed delegate. It does not establish an `HwndSource`, HWND creation or ownership, a `DpiChanged` event owner, `WM_DPICHANGED` receipt or dispatch, pointer provenance from Windows, suggested-rectangle application, `SetWindowPos`, per-monitor awareness, monitor transitions, non-client scaling, layout or rendering updates, input-coordinate conversion, Windows message-loop integration, native Windows execution, or equivalent Linux/macOS behavior. It does not certify full HWND DPI behavior or complete WPF `PresentationCore` parity.
