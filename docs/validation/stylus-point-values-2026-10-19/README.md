# StylusPoint and StylusPointDescription validation — 19 October 2026

Status: **bounded accepted** for the passive managed value and description contract on exact current base `5fca140b2430f5142d686670d0815ed71e005f68`. Genuine Windows WPF runtime execution and localized exception-resource execution remain **HOLD**. This dossier accompanies the [consumer guide](../../stylus-point-values.md).

## Accepted implementation domain

The integrated technical delivery is exactly four new repository files and adds no separate executable fixture. The two product files remain byte-identical to the independently reviewed technical seal. Root admission adjusted only the two repository test files so the actual `RPF.Presentation.Tests` project satisfies its full analyzer policy:

| Path | SHA-256 |
| --- | --- |
| `src/RPF.PresentationCore/StylusPoint.cs` | `04f05c104820e8c57ee707438e5dba672fb7e96ebab31d42eda92c62fad95f5a` |
| `src/RPF.PresentationCore/StylusPointDescription.cs` | `9baeadc534075729f798d2700f8824c540475633ea384a58aed19df927693245` |
| `tests/RPF.Presentation.Tests/StylusPointTests.cs` | `82c78d8189fb2babb0698e764c519082f9149ed4159052247a8ff8312a084141` |
| `tests/RPF.Presentation.Tests/StylusPointDescriptionTests.cs` | `961c4d919c612111633ce8594e12fc32c2fe4289ed688ad02314f9dc774ae9e4` |

The test admission amendment adds scoped `SuppressMessage` attributes for canonical numeric vectors, exact floating-point comparisons, reflection helpers, and private helper documentation. It also assigns an ignored reflection result to the discard and replaces its member-name literal with `nameof`. The test cases, assertions, production calls, and expected outcomes are unchanged. The sealed pre-admission test hashes were `ec2e9a4052d316d418efff77a6f49ecf0b58b027dcf01dd2c7b632c6bc85192c` and `42b3dc3f3f7a22120043caa975d04232cc329b2cd54f8234bfdef570c77a9955`, respectively.

`StylusPoint` is a public mutable struct implementing `IEquatable<StylusPoint>`, with three public constructors, mutable X/Y/pressure properties, a getter-only public description, property access and mutation, conversion to `Point`, equality operators and the canonical hash implementation. `StylusPointDescription` is a public nonsealed class with default and sequence constructors, property lookup and enumeration, ordered compatibility, common-description construction, and subset testing. Both belong to strong-named `PresentationCore, Version=10.0.0.0, PublicKeyToken=31bf3856ad364e35` and use nullable-oblivious public reference declarations.

The accepted behavior includes coordinate clamping and NaN rejection, canonical NaN-pressure acceptance, lazy default descriptions, optional-value validation, trailing-button packing, public copy-on-write, packet helpers, exact scalar/additional-data equality, ordered compatibility, preserved common metadata, identifier-based subsets, and the WPF-compatible description-identity hash caveat documented in the consumer guide.

## Source and binary authority

Canonical source authority is dotnet/wpf tag `v10.0.13`, commit [`4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/tree/4726a1a94599e1c2aa090f5326e2ca930f016c7d). Independent review rehashed locally retained originals from that pin:

| Authority | SHA-256 |
| --- | --- |
| Upstream `StylusPoint.cs` | `b1b2944d2e06bee435c6f5e9211992bef6837ffdf7d863811dd49459108b09a1` |
| Upstream `StylusPointDescription.cs` | `212b9c12a989ac1b3774a7051450aa32573b17bb4790f752bf8fa443df437303` |
| Microsoft.WindowsDesktop.App.Ref 10.0.13 `PresentationCore.dll` | `bea140c070282b1b9c42f8637218b88ec27b0ed1de2dd72fb80f138612f8efa5` |

The source supplies behavior and internal helper authority. The official reference assembly supplies public declaration authority. The retained ordinary caller compiled with zero warnings or errors against that exact reference DLL and then ran against the candidate. Normalized public metadata for both selected types hashes to `a2dd5dbc87629b5e0ca29f4eae59aef900086ac3db1b5324c855be6edd9b8e44` for both actors.

## Technical seal and independent review

The supplied exact-base archive is `stylus-point-family-v3987-exact-7ca8aa2.tar.gz`, 23,595 bytes, SHA-256 `47d4e010211a953486b4fc01da6e88d19dda13b2e55d86b927ed67de59e39f29`. Its 67,189-byte patch hashes to `2df29afbb3a45a57769f4f6787193f2648065e2ca7796433b46665f27987fc94`.

Independent review verified the outer seal manifest, the archive checksum sidecar, every archive-internal manifest row, `BASE.txt`, safe regular-file path types, case-unique relative paths, patch statistics, and byte equality between each overlay file and a clean patch application. The original patch adds 1,325 lines in the four technical paths and changes no tracked preimage on its sealed `7ca8aa2d` base. The root admission amendment above supersedes only the two test postimages; both product postimages remain identical to the seal. The `7ca8aa2d..5fca140b` interval adds the eleven-file HwndSourceParameters cohort, the DashboardReportTriageV3991 dossier, and the PrintSystemObjectPropertyChangedEventArgs product/documentation/evidence cohort; none overlaps the four technical paths. The original patch applies cleanly at `5fca140b`, preserving those later deliveries together with the earlier input-language and DisableDpiAwareness entries.

The seal's coverage evidence hashes to `01c40b31e435673e7d716417a947554ea533f9c430b32e0fd52dfc28d47e8398`. The retained normal `RPF.PresentationCore.0.1.0-preview.0.843.nupkg` hashes to `16e651b757b87f02376baf00757cce413968db916602fb75e8938b138b99a78c`, identifies repository commit `7ca8aa2d2d8c2c3be54b4fcb2f38671e2e1a9c96`, and contains the four target assemblies and dependency groups.

## Retained technical results

| Gate | `net8.0` | `net9.0` | `net10.0` | `net11.0` |
| --- | ---: | ---: | ---: | ---: |
| Strict owner Release build | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors | 0 warnings, 0 errors |
| Focused evidence total: nine repository tests plus ordinary caller | 10/10 | 10/10 | 10/10 | 10/10 |
| Source caller | pass | pass | pass | pass |
| Package-only caller | pass | pass | pass | pass |

Strict builds enabled analyzers, warnings as errors, enforced code style, one MSBuild node, and disabled shared compilation. The focused total comprises nine repository product tests plus the ordinary-caller contract. The same complete invariant observation passed from source on all four targets and from each isolated package restore.

The clean `net10.0` Cobertura receipt reports:

| Product file | Line coverage | Branch coverage |
| --- | ---: | ---: |
| `StylusPoint.cs` | 100% | 99.0909% |
| `StylusPointDescription.cs` | 100% | 100% |

One pressure mutation that accepted `2.0F` was killed by `ConstructionCoordinatesAndPressureMatchWpf`. One description mutation that accepted different property counts was killed by `CompatibilityCommonDescriptionAndSubsetsMatchWpf`. Both product sources were restored to the product hashes above, and the isolated final `net10.0` evidence total passed 10/10.

An additional exact-current composition check replayed the unchanged product files and the sealed focused tests together with the exact `HwndSourceParameters.cs` and project-local analyzer configuration from `5fca140b`. Its strict `net10.0` owner/focused build passed with zero warnings and zero errors, and its focused evidence total passed 10/10. The later printing cohort is owned by `RPF.System.Printing` and does not alter the PresentationCore build graph exercised by this check.

Root then built the actual exact-current `RPF.Presentation.Tests` project under the repository analyzer policy. The full dependency chain and final test-only admission compile completed with zero warnings and zero errors after the scoped test adjustments recorded above. Direct execution of `StylusPointTests` and `StylusPointDescriptionTests` passed all 9 repository tests with zero failures and zero skips. The separately retained ordinary-caller contract remains the tenth result in the sealed evidence totals.

## Documentation composition and replay

The combined documentation delivery retains the four technical files and adds the consumer guide, this dossier, and one bounded navigation paragraph in each of the root README, consumer index, API parity worklist, and `RPF.PresentationCore` README. It preserves the existing input-language, Disable-DPI-awareness, HwndSourceParameters, DashboardReportTriageV3991, and PrintSystemObjectPropertyChangedEventArgs product/test/documentation/evidence/navigation paths.

The deterministic combined packet pins exact current base `5fca140b2430f5142d686670d0815ed71e005f68`, records both preimages and postimages for all ten repository paths, rejects a wrong HEAD or any preimage mismatch, and applies the combined patch only after those checks. A clean detached sparse-clone replay passed the packet verifier, `git apply --check`, application, postimage comparison, tracked-path census, link/fragment/case validation, preservation checks for the HwndSourceParameters, DashboardReportTriageV3991, and PrintSystemObjectPropertyChangedEventArgs cohorts, and clean reverse apply.

## Acceptance boundary and HOLD

This evidence accepts the selected managed values, public calls, internal packet representation, four-target builds, ordinary caller binding, normalized public metadata, package delivery, and Linux-hosted managed behavior. It does not accept `StylusPointCollection`, `StylusDevice`, device enumeration, HID/tablet packet translation, event production or routing, capture, mouse promotion, operating-system integration, or a native stylus backend.

Execution against genuine Windows WPF is explicitly **HOLD** because this environment is Linux. Localized exception-resource execution is also **HOLD**: RPF currently embeds the pinned English neutral messages, and the technical run did not execute the genuine WPF satellite-resource paths under alternate cultures. The reference/source/portable results above do not broaden those two boundaries.
