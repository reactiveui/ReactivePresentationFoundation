# Input-language event payload validation — 19 October 2026

Status: **ACCEPT** the bounded passive `System.Windows.Input` payload family on exact base `a0310310dbfdc1a265ad4ffa542c3eff9715d31e`. This dossier accompanies the [consumer guide](../../input-language-event-payloads.md) and preserves the accepted AttachedPropertyBrowsableWhenAttributePresentAttribute and CollectionViewRegisteringEventArgs entries.

## Exact implementation domain

The delivery adds two production files and one focused test source. It also retains the focused project plus machine-readable authority and coverage selectors. The source, genuine-reference, package-caller, and metadata-verifier results below come from the independently reviewed technical packet; its executable verifier and caller fixtures are not shipped as product tooling.

| Path | SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/Input/InputLanguageEventArgs.cs` | `85c05a750c77596488bb1c3a22eb5531ea354df8b71faf26c614fd8887c97c52` |
| `src/RPF.PresentationCore/Input/InputLanguageEventHandler.cs` | `e845b6e466610ee77a2e86cdea90e890866ef9ed4529154a5b568cc299fd0c37` |
| `tests/RPF.Presentation.Tests/InputLanguageEventArgsTests.cs` | `d08c90c9c7a21da73068e39d8a2a3691731af9279d90a9b9dfda37514da1dde2` |

All four public types are physically owned by strong-named `PresentationCore, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35`. `InputLanguageEventArgs` is abstract with a protected constructor and two virtual getters. Both concrete event-data classes are public, nonsealed, and publicly constructible. `InputLanguageChangingEventArgs.Rejected` is a nonvirtual read/write Boolean property. The delegate is sealed by CLR delegate semantics and has the canonical nullable-oblivious sender and payload signature.

## WPF 10.0.13 authority

The metadata verifier pins the servicing source and official reference/runtime assets before comparing the candidate:

| Authority | Exact identity | SHA-256 |
| --- | --- | --- |
| WPF source archive | dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` | `468c6d66698d00c1e7fbb42c777cfb3c2f6d9af59c4742a4c6fe6ea4d151ecac` |
| Selected source file | `InputLanguageEventArgs.cs` from that archive | `79baa3aa678e78ea132e8dad9130d51e34a2331082518918978381267149f023` |
| Reference package | `Microsoft.WindowsDesktop.App.Ref` 10.0.13 | `0a3a1df1fdcc315d3eb636ccded23ba1ba43bb32557dcf75c0d9adf2c6560480` |
| Reference `PresentationCore.dll` | WPF 10.0.13 REF | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |
| Runtime package | `Microsoft.WindowsDesktop.App.Runtime.win-x64` 10.0.13 | `af044758d6bc23eca96b60c9ce13b38f211c3e736eef9458de3cadbbd3e20ff2` |
| Runtime `PresentationCore.dll` | WPF 10.0.13 win-x64 runtime | `0e605ccc78d7929eb8da4473cdcb6d7ef79db07b3f69e780745ae1f2aa5a6e31` |

The reference assembly supplies public declaration authority. The runtime assembly and source supply private-field and managed-body authority. The verifier reads PE metadata and IL without loading or executing Windows WPF.

## Verified contract and behavior

The constructors preserve both supplied culture references, including null at runtime. The base getters are virtual and a derived test reverses their observations. `Rejected` defaults to `false` and round-trips both Boolean values. Direct typed delegate invocation preserves sender and payload identity, including null.

Exact selected public metadata agrees with the official reference assembly for all four candidate targets. Exact selected private fields and symbolic managed IL agree with the official runtime assembly: direct reference storage in the base constructor, direct base construction in the changed carrier, explicit `false` initialization plus direct Boolean accessors in the changing carrier, and runtime-implemented delegate methods with no IL bodies. Six deliberate public-contract mutations are rejected per comparison.

The retained technical results are:

| Gate | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | ---: | ---: | ---: | ---: |
| Strict owner Release build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Focused tests | 9/9 | 9/9 | 9/9 | 9/9 |
| Selected REF/runtime metadata and IL | pass | pass | pass | pass |
| Package-only caller | pass | pass | pass | pass |

Whole-file coverage of `InputLanguageEventArgs.cs` is 13/13 executable lines. The file has no executable branch points. `InputLanguageEventHandler.cs` is declaration-only; its generated runtime methods have no managed bodies and therefore no executable-line denominator.

The genuine-reference caller was compiled against the pinned official reference and replayed against the candidate, reporting `pairs=9;order=122;rejected=false;virtual=reverse`. The source caller produced the same observation. The normal `RPF.PresentationCore` package version `0.1.0-inputlanguagev3972` has SHA-256 `12c6778a0f84a4ff35c84bfd518483bae46e7aacb4662291593f82d012c74375`, contains `PresentationCore.dll` and XML documentation for all four targets, and passes a package-only caller on each target.

## Guarded current-base replay

The technical handoff is pinned to exact base `a0310310dbfdc1a265ad4ffa542c3eff9715d31e`. Its deterministic sorted NUL-delimited 20-entry manifest has SHA-256 `78863a0520b456e970368b499e2fe402cfd359ffbcc3e26c46c0142ef8178b71`. Independent verification checked the manifest file set and hashes, the 14 payload postimages, base pin, safe relative paths, case uniqueness, and absence of symlink traversal. The guard's nine negative controls cover traversal, absolute and backslash paths, dot segments, case collisions, malformed non-NUL framing, symlink traversal, wrong base, and deterministic regeneration. Its apply/cleanup round trip leaves the index untouched.

The interval audit from `cb104c24e5462aa61071169da6d41ffdb9fdbe41` through this base records no overlap with the selected `PresentationCore` owner paths. The intervening SCTK repair, accepted attached-property contract, and accepted collection-view-registering carrier remain preserved in the combined documentation overlay.

A fresh sparse-clone owner-build attempt first identified and supplied the repository's tracked solution, branding, generator, and schema prerequisites. The retry was cancelled without an error after prolonged shared-runner compiler contention. It is a fixture-preparation observation only and contributes no build or test pass claim; the acceptance counts above come from the exact-`a0310310` retained technical run and the independent packet, receipt, hash, and guard review.

## Acceptance boundary

This evidence accepts four passive event types and their package delivery. It does not add or validate `InputLanguageManager`, event registration or production, an operating-system keyboard-layout change, a dispatcher/input pipeline, native behavior, Windows execution, or complete WPF input-language compatibility. The frozen machine-readable worklists remain historical and are not regenerated by this scoped delivery.
