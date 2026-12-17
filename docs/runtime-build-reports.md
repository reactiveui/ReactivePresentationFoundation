# Runtime build report follow-up

## Latest external dashboard report — 2026-10-18 03:32 UTC

Publication `8425a4a7c23f5af54bf684c06dd25ea47e53818b` at 2026-10-18 03:32:39 UTC tests frozen source `82fb5c8b87a8717744e84398227a2839474c0829`. Both hosts passed native and first-party Servo adapter helpers, packed 21 fresh `0.1.0-preview.0.714` packages and published the dashboard. The report records exact-source package provenance and matching consumed/published payload hashes. The independent package/publish path continued after the full-solution failures; it does not establish a clean solution build.

The report explicitly resolves the earlier pinned WindowsDesktop input failure: fresh isolated Windows restore supplied `8.0.32`, `9.0.21` and `10.0.13`, each matching its source-declared SHA256, with all three downloads in all four PresentationCore target-framework restore records. No cache seeding or stale package substitution was used. This is external Windows evidence from the reporting host, separate from root's earlier local Linux restore checks. The older `.674` failure and its receipts below remain historical.

Both full multi-target Release solution builds failed with zero warnings and four PSH1313 errors: two synchronous `WpfCompatibilityHost.Launch` calls in `tests/RPF.Baml.Tests/BamlLoaderTests.cs`, in `ActivatesOriginalSdkBinary` and `ActivatesTypedOriginalConnector`, each repeated for net10.0 and net11.0. The private test-only correction replaces those two calls with `await WpfCompatibilityHost.LaunchAsync(...)`, retaining the integer results, existing child-count assertions and synchronous fixture entry points. It changes no product source or analyzer severity.

Root applied the exact two-line correction and built the actual BAML test project with normal analyzers enabled for Release/net10.0: zero warnings and errors. Its focused `BamlLoaderTests` passed 10/10 on Linux x64 with .NET 10.0.13, including both corrected calls; the bounded process exited zero without timeout. The source hashes, exact diff and raw receipts retain the verification scope. This test-only section adds no product executable code, so a new-product-code coverage percentage is not applicable. Root did not execute Windows tests. A clean Windows/Linux full solution across all four declared target frameworks at corrected source remains pending external verification.

Linux passed the non-skipped dashboard TUnit probe (1/1), recorded all 55 positive fields and exited normally. Windows failed its probe (0 passed/1 failed) after `RichTextBox.Copy()` returned Open / Win32 5 / native status -6. All 11 attempts within the requested 100 ms wait sampled opener HWND `0x0` with unavailable identity; the caller process was in session 1. The application propagated exit 1 and the existing assertion failed after 5.61 seconds, without a hang or timeout. The clipboard incident remains **OPEN / runtime acceptance HOLD**, cause **UNKNOWN**. A sampled content owner does not identify an opener or establish AnyDesk as the cause.

Dashboard smoke coverage was 28.47% lines / 22.23% branches on Windows and 29.58% / 23.70% on Linux. These percentages describe one dashboard scenario, not executable change coverage or the full suite. Original reporting-host raw logs and artifacts are excluded from the published report. External Servo engine verification and its five earlier failures remain open; physical input/audio, hardware GPU behavior, desktop visual inspection and the full test suite remain outside this evidence.

## Local fresh-cache restore verification — 2026-10-18

The pinned WindowsDesktop restore dossier records independent empty-cache Linux restores of the actual PresentationCore project under default evaluation and `EnableWindowsTargeting=true`. Both graphs contain all three reviewed WindowsDesktop pins in all four target frameworks; actual downloads match all three pinned PresentationFramework SHA256 values. Both runs also pass the four unchanged production input/hash targets per scenario using normal isolated-cache resolution, without a `NuGetPackageRoot` override. The earlier failed Windows-targeting attempt remains recorded as a temporary-filesystem space failure; the successful retry used a new cache and no package copying.

This verifies materialization for the already-corrected local source, with public restore input hashes retained. It adds no production patch and does not validate the older source tested by report `d44973f6`. Windows full solution, 21-package pack, fresh SDK/dashboard/TUnit and runtime/coverage acceptance remain pending. Clipboard Open / Win32 5 / native -6 remains **OPEN / runtime acceptance HOLD**, cause **UNKNOWN**; AnyDesk was a sampled content owner, not an identified opener or established cause.

## Historical external dashboard report — 2026-10-18 00:12 UTC

The report provenance and acceptance boundaries pin publication `d44973f60bc64513087c1cf36c6e0c9f9c7769ae` at 2026-10-18 00:12:08 UTC to tested source `eaaa28d5f037798663a4f90a01b07ed118dde0cd`, tree `5f231756d7ce19e1e927db7d9b76b7393fa4e04a`. This is an older tested source, not verification of later main changes. The report explicitly marks the previous 56 distinct analyzer failures resolved; those failures are historical, not the current blocker.

Linux passed the full multi-target Release solution with zero warnings/errors, packed 21 fresh `.674` packages, published the dashboard, passed its non-skipped TUnit probe (1/1), recorded all 55 positive fields and exited normally. Dashboard coverage was 29.35% lines / 23.19% branches. This is dashboard smoke coverage, not executable change coverage or the full test suite.

Windows passed native and first-party Servo builds, then failed with three missing compiler inputs: pinned WindowsDesktop reference version 8.0.32 for net8.0, and 10.0.13 for net10.0 and net11.0. The pinned 9.0.21 file existed and matched its expected hash. Fresh pack repeated those errors and added seven cascading MSB4181 failures, producing only the partial RPF.Core `.674` package. Windows dashboard publish, test, runtime and coverage were blocked. The published summaries do not supply original host logs or raw restore graph/cache artifacts.

The restore declaration in the tested `build/PresentationCore.GenericForwarders.props` restricted its existing single multi-version `PackageDownload` item to evaluations with empty `TargetFramework`. NuGet collects download requirements during inner per-framework evaluations, where that property is populated. The correction removes this outer-only condition and updates its comment, preserving pinned versions, hashes, aliases, file checks and package-dependency behavior. Root applied this minimal correction. In the isolated four-framework fixture, the original graph was generated and its validator rejected the missing downloads; the corrected graph was generated and passed with exactly the three pinned downloads in each framework. The actual RPF.PresentationCore production-project graph also passed validation with the same exact three pinned downloads in all four target frameworks. At that graph-only stage, fresh-cache materialization was unverified; the local follow-up above supplies Linux materialization evidence. Windows acceptance remains pending. Graph generation alone cannot prove download or runtime success. Linux's cached success does not establish correct restore declarations, and the Windows summaries do not establish a network or SDK cause.

The subsequent forwarder download deduplication validation covers incoming source `5d8de9ec`. Its SDK-generated duplicate fixture records two raw WindowsDesktop download items and `NU1505` before the change, then one raw item, no `NU1505`, and exactly the three reviewed graph pins in all four frameworks after it. The actual production-project graph also passes its pin validator with Windows targeting enabled. Those local graph checks alone did not establish materialization; the separate fresh-cache follow-up above now supplies that Linux evidence. Windows build/runtime acceptance remains pending.

The Windows clipboard incident remains **OPEN / runtime acceptance HOLD**, with cause **UNKNOWN**. This run did not reach `RichTextBox.Copy()` and supplies no new clipboard observation. The earlier Open / Win32 5 / native status -6 result remains unresolved; AnyDesk was a sampled content owner, not an identified opener or established cause. External Servo engine verification and its five earlier failures remain open. Physical input/audio, hardware GPU behavior, desktop visual inspection and the full test suite remain outside this report's scope. Earlier sections below retain source-bound historical observations.

## Historical external dashboard report — 2026-10-17 18:28 UTC

The retained report and provenance pin publication `55fe43d6a3ba8829c9bac079feaf95abeb3fafbb` to tested source `e5641bfb3255e053cb5856dcebe9753f9ce96a16`. Both hosts passed native and first-party Servo adapter helpers, full Release builds with zero warnings/errors, fresh packs of 21 `.606` packages, and dashboard publish. Consumed package and native-binary hashes matched the fresh outputs. Linux passed its single dashboard TUnit probe, with 55 positive report fields and a supplemental normal exit within six seconds.

Windows failed the single dashboard TUnit probe after `RichTextBox.Copy()` returned Open / Win32 5 / native status -6. All 11 attempts within the requested 100 ms wait recorded opener HWND `0x0` and unavailable identity. The AnyDesk content-owner sample does not identify the opener. The process propagated exit 1 without hanging; successful dashboard completion remains unverified. The failure remains **OPEN / runtime acceptance HOLD**, with cause **UNKNOWN**; neither an environment cause nor a stale binary is established.

The tested source includes opener-history diagnostic commit `63e7e17ae363ad4df76ab10e0cb475ddb85e1e48`; read-only comparison confirms the native clipboard diagnostic files are unchanged through `e5641bfb`. This report exercises those diagnostics but does not resolve the incident. A subsequent same-process UI-thread Win32-context preflight diagnostic is in progress and has no accepted runtime result. Later root parity changes are outside this report's tested source. The report covers the dashboard scenario, not the full test suite, physical input/audio, hardware GPU behavior, external Servo engine or desktop visual inspection. Earlier source-bound observations below remain historical.

## Historical Windows clipboard diagnostic follow-up — 2026-10-17

The latest frozen report and opener-history dossier retain publication `25bb8809b150c464ebedf595c509641eb9dc2b88`, testing `cbc57dd30d25160787386a8fefc1f29821768635`. Both hosts built and packed 21 fresh `.584` packages with zero warnings/errors. Linux passed with 55 report lines. Windows `RichTextBox.Copy()` still failed at Open / Win32 5 / native STATUS -6 and exited normally with code 1 in 5.59 seconds. STATUS -6 is an operation result. The content-owner sample does not identify the opener or establish that AnyDesk caused the failure.

The subsequent Rust change records an ordered history of actual opener samples for every failed Open attempt, bounded at 11, preserving the original error before diagnostic queries. Retry timing remains 11 attempts and 100 ms requested wait. Root's exact-module Rust 1.99/LLVM 23 harness passed 27 tests: 178/178 pre-test module lines and 44/44 branches, including 40/40 changed diagnostic lines and 12/12 branches. Canonical Cargo/full clipboard TLS and forwarding coverage, and native Windows replay, remain unverified. The Windows incident remains OPEN / runtime acceptance HOLD; historical V738 receipts are unchanged.

## Windows clipboard repair follow-up — 2026-10-17

The 06:32 UTC dashboard publication (`eedc44fc4206c5a09c59795917650bdb17a603e5`) reports the 17 CodeAnalysis qualifications resolved; the five earlier external Servo engine failures remain open. The historical sections below retain their original source-bound observations.

The native clipboard repair dossier records 21 passing focused Rust tests and an actual independent operational coverage gate: 143/145 changed logical lines (98.6207%), including two explicitly unobserved Windows forwarding/TLS lines, and 32/32 branches. It addresses the ownerless `OpenClipboard(NULL)` publication route using a thread-owned hidden window and bounded open contention retries. Linux metadata-only ABI compilation and injected-syscall tests do not establish an actual Windows link, clipboard runtime success or dashboard rerun; that verification remains HOLD.

The `CP_dashboard-runtime-reports` branch contains external build/runtime observations. It is inspected through the fetched `FETCH_HEAD` without checking out or merging that branch. Fetching a named branch alone does not update its remote-tracking ref. Fixes belong on `main`. A report's tested source, publication time and environment determine what it can establish; publication after a fix does not verify that fix when the report tested older source.

## Historical CodeAnalysis qualification follow-up

These build failures describe older tested source. The latest 2026-10-18 report above marks the earlier analyzer failures and missing Windows reference inputs resolved; the current reported build blocker is the separate pair of BAML blocking API calls.

The [latest retained report](../validation/COHORTS.md), published in commit `478f97a3220524302248086eea7f832231d6a909` at 2026-10-17 03:01:09 UTC, tests frozen source `36059808ce942e435b92170d9171fb00a9f84c1a`. The [triage and provenance](../validation/COHORTS.md) and [machine-readable handoff](../validation/COHORTS.md) distinguish this run from the older sections preserved in the report. Windows passed its unchanged clean-checkout guard on the case-insensitive filesystem, externally verifying the checkout-path correction at this source.

Both hosts passed native and first-party Servo adapter compilation, then failed the full Release solution with zero warnings and 68 CS0234 errors per host: 17 attribute locations in six PresentationFramework files repeated across net8.0/net9.0/net10.0/net11.0. The new `System.Windows.Diagnostics` namespace captures relative `Diagnostics.CodeAnalysis` references. Fresh pack failed on both hosts, producing only `RPF.Core` version `.495`; no fresh SDK package, dashboard publish, dashboard test or runtime verification followed.

The correction was already committed and pushed to `main` in `b83136cdcefcfb374212235ded8cfa1abd94243e` at 02:32:02 UTC: all 17 attributes use `global::System.Diagnostics.CodeAnalysis`. It is an ancestor of inspected main `9dcec15e`; the six files match the fix commit and current worktree. The [retained diff](../validation/COHORTS.md) records an existing correction, not an unapplied proposal. Publication after the correction does not verify it: the report tests older source.

Existing local evidence records successful Linux Release/net10.0 PresentationFramework compilation with zero warnings/errors: [the committed fix build](../validation/COHORTS.md) took 57.99 seconds, and [root's v231 build](../validation/COHORTS.md) took 49.25 seconds. The latter includes additional uncommitted work and is not a pristine build of main. A fresh Windows/all-four-framework solution, complete package set and dashboard publish/TUnit/runtime replay at a source containing `b83136cd` remain pending. The report excludes the external Servo engine and supplies no new trace evidence; all five earlier Servo failures remain open. Original reporting-host raw logs/TRX and exact current OS/SDK versions are absent; older embedded run details do not establish the new run's environment.

## Earlier checkout-path follow-up

The [earlier retained report](../validation/COHORTS.md), published in commit `963560938ed2ed1e277e5e853e17fa67742e0e1a` at 2026-10-17 00:07:52 UTC, tests frozen source `8b6583bece7e3c14a5207acadf3a745a97022ac7`. Its [commit metadata](../validation/COHORTS.md) preserves the original `+01:00` timestamp. Root fetched it at 01:39 UTC. Linux passed the full Release build with zero warnings/errors, fresh pack (19/19), dashboard publish and the TUnit probe (1/1; four windows and 54 checks). Windows completed checkout but failed the clean-checkout guard because three pairs of tracked evidence paths differ only by case. It ran no builds or tests; Windows product behavior remains unassessed at that source.

The path correction gives three existing evidence files distinct names: `validation/DesignerSerializationOptionsParity/records/Metadata-build.txt` becomes `Metadata-project-build.txt`, and `validation/MatrixConversionParity/records/final-Metadata-build.txt` and its `.gz` companion become `final-Metadata-project-build.txt` and `final-Metadata-project-build.txt.gz`. Root independently verified all three as `R100` renames with identical old/new blob IDs; the [staged rename receipt](../validation/COHORTS.md) records preserved evidence contents.

The read-only [checkout-path checker](../tools/CheckCheckoutPaths.cs) inspects the Git index by default, or a frozen tree with `--tree COMMIT`:

```sh
dotnet run --file tools/CheckCheckoutPaths.cs
dotnet run --file tools/CheckCheckoutPaths.cs -- --tree COMMIT
```

Root's strict checker run on Linux reproduced the [three original collisions](../validation/COHORTS.md) in pre-fix commit `b42ddd52`, returning [exit 1](../validation/COHORTS.md) without compiler diagnostics. The staged rename index then passed, returning exit 0 with [35,643 tracked paths checked and no collisions](../validation/COHORTS.md). The [checker source SHA256](../validation/COHORTS.md) pins the verified helper.

This is a read-only Git-path gate run on Linux. Its scope is case-insensitive file and directory collisions, including conflicting file/directory prefixes. It does not validate every Windows filename rule or inspect untracked files or unstaged worktree changes. The later report above verifies the clean Windows checkout after the rename; Windows product validation remains bounded by that run's CS0234 failure. Neither report supplies new external Servo-engine evidence.

## Retained reports at 2026-10-16 21:34 UTC

Four published report snapshots are retained with their original contents and provenance in [DashboardBuildReports](../validation/COHORTS.md). The inspected report-branch head at that historical check was `c61fc82086d2f2a210dca5b786dbdd2f710be77d`. Its only change since the previous inspection adds resolution verification to `LiveTestingErrors.md` and retains the original failed-run account.

| Publication UTC | Tested source | Observation | Current interpretation |
|---|---|---|---|
| 2026-10-16 21:23:51 | `89efbf360a3ec88353a5fbbcb11d7bfbb41c46a3` | Clean Windows/Linux full Release solution across net8/net9/net10/net11: zero warnings/errors; fresh pack 19/19; dashboard publish, TUnit probe (1/1 per host), shared live state/controls, four windows and process exit passed. | Both PSH1003 corrections and the missing-SDK package block are externally verified resolved at this source. External Servo engine and its five earlier failures were not tested. |
| 2026-10-16 19:32:22 | `a90bb8b1a09778c037f016f0a99dbe02e10eb910` | Windows and Linux solution/pack blocked by two unique PSH1003 locations, repeated across net8/net9/net10/net11; 13/19 packages; dashboard publish blocked, zero dashboard tests, runtime not launched. | Both source locations are addressed as described below. This report does not test those corrections. |
| 2026-10-16 17:42:34 (observed October 15) | `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b` | Real Servo engine matrix: 479/484 passed, five failures. | Two popup-completion and three initial-hover failures remain unresolved observations. |
| 2026-10-15 20:09:25 | `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b` | Windows setup: solution clean; matrix 8,834 passed, two failed, six skipped; generated baseline source closure and SDK fixture cleanup failures. | Source changes exist; these retained reports contain no fresh Windows success verification. |

The reports exclude original raw host logs, TRX and coverage. The retained gzip snapshots preserve the exact published text, not those absent original artifacts. The [latest triage and issue handoff](../validation/COHORTS.md) pins the report blob, SHA256, tested tree and verification limits. Repetition of the original PSH1003 locations across hosts, target frameworks and build phases is not evidence of recurrence after a fix. The earlier reports tested different source.

The successful run used fresh package version `0.1.0-preview.0.427` and a run-local feed on each host; the report states that cached and freshly built SDK package hashes matched. Dashboard smoke coverage was 34.39% line / 27.57% branch on Windows and 34.90% / 28.40% on Linux. These percentages describe the dashboard smoke scope. The resolution section does not restate the exact SDK, OS versions or full commands; the original failure section's settings must not be silently treated as new-run provenance.

The remaining new diagnostics are infrastructure or informational observations: 34 nonfatal Xvfb missing-keysym warnings (17 identities twice), X11 socket mode/listener messages and two informational `RPF0004` publish notices. The application probe passed; no new product failure or independent product fix follows from these messages. Physical input, physical audio, hardware GPU behavior and desktop visual inspection remain outside the report's runtime scope.

## PSH1003 corrections and independent local verification

`PlatformWpfWindow.CreatePopupConfiguration` passed mutable `Rect` by `in` reference. Commit `8079ce3d0fbf485db44fb14384c9b39fc6cca731` (2026-10-16 17:44:32 UTC) changed the private parameter and both calls to ordinary value passing. The latest external report tests descendant `89efbf36` and verifies compilation on Windows/Linux across all four target frameworks.

The other location was the private `MediaControlsTests.CheckPublishedVideo` helper. Only its `Rect` parameter's `in` modifier was removed; its body and three existing ordinary-expression calls were unchanged. The frozen file SHA256 is `f3f6a4a08f291293452857d22b1d2c903d5af4e9b7657a7f64360f1dc9ef2a81`. This is a test-helper signature correction, with no executable product change. Its commit `fb448e36` is also an ancestor of the externally verified source.

Root's subsequent strict Release/net10.0 Linux x64 Media build completed with zero warnings/errors in 19.43 seconds, and the complete Media suite passed 62/62 on 2026-10-16 at 19:54:29–19:54:32 UTC. Its first consumer-build attempt lacked restored assets; a targeted restore preceded the successful build. No tests executed before that retry. The full hourly-v6 verification finished at 19:54:32.452 UTC: six suites passed 2,884/2,884 tests and two sample builds exited zero; all 1,009/1,009 runtime-hash restoration checks matched. The [root acceptance receipt](../validation/COHORTS.md) links these outcomes to the frozen source; the [evidence index](../validation/COHORTS.md) identifies retained raw logs, TRX and pins. These are local verification results, not a fresh Windows/all-target-framework solution, package or dashboard runtime report. The fix and three-report evidence packet were pushed to `main` in unsigned commit `fb448e36`.

## Earlier observations remain bounded

The Windows baseline source-copy omission was addressed by `950fe152458fea57c496b59f96dc12f8065a2e03`, which adds `MediaViewportLabWindow*.cs` to the linked-source closure. The SDK fixture cleanup was addressed by `601c7e984410626096952f7d624d920122aca6b3`, which executes the generated fixture in a bounded child process so Windows mappings can be released before directory deletion. Both changes are ancestors of the latest successful source, but the new dashboard probe does not report rerunning those individual fixtures. The original setup report predates both changes. Its “fixes proposed, not applied” status describes that original snapshot, not current source.

The five Servo failures remain open. The popup test did not trace whether evaluation had completed before closure became observable. The initial-hover diagnostics establish target geometry when inspected, not hit-test readiness when the initial move was sent. Read-only source inspection establishes neither a production defect nor a fixture cause. There is no provisioned real Servo engine in this workspace and the original host traces are absent. Do not weaken assertions, add retries, change runtime ordering or infer framework-version causality from these records. Preserve the five failures while obtaining a real-engine ordering trace. See the [retained investigation](../validation/COHORTS.md).

The pending-close test now has a bounded failure-only public-state trace. Its fields, preservation limits and next-report handling are described in [Servo popup diagnostics](servo-popup-diagnostics.md). The trace source compiled locally, but no native Servo test ran, so it is not yet new runtime evidence.

That historical tested source `89efbf36` predates both trace commits (`02c5ad23` for `SERVO_POPUP_PENDING_CLOSE_TRACE`, `25a902e3` for `SERVO_SCALED_INPUT_TRACE`). Neither marker appears in the new published report, and that report explicitly excludes external Servo engine verification. It supplies no new ordering evidence or resolution for the two pending-close and three initial-hover failures. A useful independent follow-up is a real-engine run at a source containing both diagnostics, retaining complete host logs/TRX, markers, source/tree, engine binary/version, framework and scale. No assertion change, retry or production fix is justified by the latest evidence.

## Next report check

The latest inspected report head, `8425a4a7c23f5af54bf684c06dd25ea47e53818b`, was published at 2026-10-18 03:32:39 UTC. Based on the user's roughly three-hour cadence, the next report is estimated at approximately **2026-10-18 06:32 UTC**; this is an estimate, not a publication guarantee. The earlier [22:37 UTC branch check](../validation/COHORTS.md) found no new report at that time. No background polling or automation is installed by this documentation.

A read-only check can run while remaining on `main`:

```sh
git fetch origin CP_dashboard-runtime-reports
git log -8 --format='%H %cI %s' FETCH_HEAD
git show FETCH_HEAD:docs/runtime-issues/LiveTestingErrors.md
```

Compare the branch head and report blobs with the retained provenance. If unchanged, record no new evidence. If changed, retain the exact new report and its commit/blob/SHA256, tested source/tree, hosts, SDK, target frameworks, commands and outcomes before triage. Distinguish source corrections, independently verified local results and unresolved external observations. Keep original failures visible and ask the reporting host for missing raw evidence when causal investigation requires it.

The historical hourly-v6 broad-suite/example gate was **2026-10-16 20:54:33 UTC**, one hour after that run completed. Root tracks any later verification gate. A report-branch inspection does not require suites to rerun and does not change their cadence.

Initial-hover traces and their evidence limits are documented in [Servo hover diagnostics](servo-hover-diagnostics.md).
