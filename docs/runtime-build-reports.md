# Runtime build report follow-up

The `CP_dashboard-runtime-reports` branch contains external build/runtime observations. It is inspected through its remote-tracking ref without checking out or merging that branch. Fixes belong on `main`. A report's tested source, publication time and environment determine what it can establish; publication after a fix does not verify that fix when the report tested older source.

## Retained reports at 2026-10-16 19:50 UTC

Three published reports are retained with their original contents and provenance in [DashboardBuildReports](../validation/DashboardBuildReports/README.md). The latest inspected report-branch head is `5322c3f0f848d0d14f7ae7b0228c919f7831777e`.

| Publication UTC | Tested source | Observation | Current interpretation |
|---|---|---|---|
| 2026-10-16 19:32:22 | `a90bb8b1a09778c037f016f0a99dbe02e10eb910` | Windows and Linux solution/pack blocked by two unique PSH1003 locations, repeated across net8/net9/net10/net11; 13/19 packages; dashboard publish blocked, zero dashboard tests, runtime not launched. | Both source locations are addressed as described below. This report does not test those corrections. |
| 2026-10-16 17:42:34 (observed October 15) | `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b` | Real Servo engine matrix: 479/484 passed, five failures. | Two popup-completion and three initial-hover failures remain unresolved observations. |
| 2026-10-15 20:09:25 | `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b` | Windows setup: solution clean; matrix 8,834 passed, two failed, six skipped; generated baseline source closure and SDK fixture cleanup failures. | Source changes exist; these retained reports contain no fresh Windows success verification. |

The reports exclude original raw host logs, TRX and coverage. The retained gzip snapshots preserve the exact published text, not those absent original artifacts. Repetition of the same PSH1003 locations across hosts, target frameworks and build phases is not evidence of recurrence after a fix. The earlier reports tested different source.

## PSH1003 corrections and independent local verification

`RustWpfWindow.CreatePopupConfiguration` passed mutable `Rect` by `in` reference. Commit `8079ce3d0fbf485db44fb14384c9b39fc6cca731` (2026-10-16 17:44:32 UTC) changed the private parameter and both calls to ordinary value passing. The latest external report still tests older `a90bb8b1`.

The remaining location was the private `MediaControlsTests.CheckPublishedVideo` helper. Only its `Rect` parameter's `in` modifier was removed; its body and three existing ordinary-expression calls were unchanged. The frozen file SHA256 is `f3f6a4a08f291293452857d22b1d2c903d5af4e9b7657a7f64360f1dc9ef2a81`. This is a test-helper signature correction, with no executable product change.

Root's subsequent strict Release/net10.0 Linux x64 Media build completed with zero warnings/errors in 19.43 seconds, and the complete Media suite passed 62/62 on 2026-10-16 at 19:54:29–19:54:32 UTC. Its first consumer-build attempt lacked restored assets; a targeted restore preceded the successful build. No tests executed before that retry. The full hourly-v6 verification finished at 19:54:32.452 UTC: six suites passed 2,884/2,884 tests and two sample builds exited zero; all 1,009/1,009 runtime-hash restoration checks matched. The [root acceptance receipt](../validation/DashboardBuildReports/records/20261016-v15/root-verification/acceptance.json) links these outcomes to the frozen source; the [evidence index](../validation/DashboardBuildReports/README.md#independent-root-verification) identifies retained raw logs, TRX and pins. These are local verification results, not a fresh Windows/all-target-framework solution, package or dashboard runtime report. The fix and three-report evidence packet were pushed to `main` in unsigned commit `fb448e36`.

## Earlier observations remain bounded

The Windows baseline source-copy omission was addressed by `950fe152458fea57c496b59f96dc12f8065a2e03`, which adds `MediaViewportLabWindow*.cs` to the linked-source closure. The SDK fixture cleanup was addressed by `601c7e984410626096952f7d624d920122aca6b3`, which executes the generated fixture in a bounded child process so Windows mappings can be released before directory deletion. The original setup report predates both changes. Its “fixes proposed, not applied” status describes that original snapshot, not current source.

The five Servo failures remain open. The popup test did not trace whether evaluation had completed before closure became observable. The initial-hover diagnostics establish target geometry when inspected, not hit-test readiness when the initial move was sent. Read-only source inspection establishes neither a production defect nor a fixture cause. There is no provisioned real Servo engine in this workspace and the original host traces are absent. Do not weaken assertions, add retries, change runtime ordering or infer framework-version causality from these records. Preserve the five failures while obtaining a real-engine ordering trace. See the [retained investigation](../validation/DashboardBuildReports/records/20261016-v15/servo-readonly-investigation.json).

The pending-close test now has a bounded failure-only public-state trace. Its fields, preservation limits and next-report handling are described in [Servo popup diagnostics](servo-popup-diagnostics.md). The trace source compiled locally, but no native Servo test ran, so it is not yet new runtime evidence.

## Next report check

The requested cadence is roughly three hours between external build starts. The next expected build start is about **2026-10-16 20:34 UTC**; report publication follows completion and may be substantially later. The retained triage's 20:35 UTC check is an initial branch inspection, not a promise that a report exists then. No background polling or automation is installed by this documentation.

A read-only check can run while remaining on `main`:

```sh
git fetch origin refs/heads/CP_dashboard-runtime-reports:refs/remotes/origin/CP_dashboard-runtime-reports
git log -8 --format='%H %cI %s' refs/remotes/origin/CP_dashboard-runtime-reports
git show refs/remotes/origin/CP_dashboard-runtime-reports:docs/runtime-issues/LiveTestingErrors.md
```

Compare the branch head and report blobs with the retained provenance. If unchanged, record no new evidence. If changed, retain the exact new report and its commit/blob/SHA256, tested source/tree, hosts, SDK, target frameworks, commands and outcomes before triage. Distinguish source corrections, independently verified local results and unresolved external observations. Keep original failures visible and ask the reporting host for missing raw evidence when causal investigation requires it.

Existing broad suites and examples must next start no earlier than **2026-10-16 20:54:33 UTC**, one hour after hourly-v6 completion. A report-branch inspection does not require those suites to rerun and does not change that gate.

Initial-hover traces and their evidence limits are documented in [Servo hover diagnostics](servo-hover-diagnostics.md).
