# Dashboard build report evidence

This directory retains published report snapshots from October 16–17, including the four original October 16 snapshots. Reports are read from the fetched `CP_dashboard-runtime-reports` branch head. Report-branch access was fetch plus read-only Git inspection; the branch was not checked out or merged. See the [follow-up guide](../../docs/runtime-build-reports.md) for correction status, verification limits and the next branch-check workflow.

## Published snapshots

The [latest triage](2026-10-17-478f97a3/TRIAGE.md) and [issue handoff](2026-10-17-478f97a3/triage.json) record the October 17 CS0234 report: Windows checkout collisions are externally resolved; the qualification fix is already on main in `b83136cd` with local Linux/net10.0 compilation evidence, while fresh Windows/all-TFM solution, complete pack and dashboard replay remain pending. All five earlier external Servo failures remain open. The [packet checksums](2026-10-17-478f97a3/SHA256SUMS) pin the retained evidence.

The [October 16 triage and issue handoff](records/20261016-v41/triage.json) records the earlier resolution report, source/report commits, original blob ID, SHA256 values, scope and unresolved Servo follow-up. The [previous dated triage](records/20261016-v15/triage.json) is a historical inspection receipt: its “scheduled” Media verification status predates the completed root verification described in the guide.

| Snapshot | Report commit | Tested source | Scope |
|---|---|---|---|
| [CodeAnalysis failure and checkout resolution](2026-10-17-478f97a3/LiveTestingErrors.md) | `478f97a3220524302248086eea7f832231d6a909` | `36059808ce942e435b92170d9171fb00a9f84c1a` | Published 2026-10-17 03:01:09 UTC. Both hosts: native/adapter pass; solution fails with 68 CS0234 errors; pack incomplete; zero dashboard tests/runtime. Tested source predates the already-committed qualification fix. Windows clean-checkout guard passed. |
| [Dashboard resolution verification](records/20261016-v41/20261016T212351Z-LiveTestingErrors.md.gz) | `c61fc82086d2f2a210dca5b786dbdd2f710be77d` | `89efbf360a3ec88353a5fbbcb11d7bfbb41c46a3` | Windows/Linux all-TFM solution clean; pack 19/19; published dashboard probe and four windows passed on each host. External Servo engine not verified. |
| [Live testing errors](records/20261016-v15/20261016T193222Z-LiveTestingErrors.md.gz) | `5322c3f0f848d0d14f7ae7b0228c919f7831777e` | `a90bb8b1a09778c037f016f0a99dbe02e10eb910` | Windows/Linux PSH1003 build blockers; no dashboard test/runtime execution. |
| [Servo engine validation](records/20261016-v15/20261016T174234Z-servo-engine-validation.txt.gz) | `766baa64c0ade3c3a5f73225adbd12f62de1b305` | `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b` | October 15 real-engine observations: 479 passed, five failed. |
| [Windows environment verification](records/20261016-v15/20261015T200925Z-environment-verification.txt.gz) | `f548971b834f7852a293a034fc86b3e6911b9512` | `b85db399b36ab25a2e4d3c572b6d93bcbcd8663b` | October 15 setup, baseline copy and SDK fixture cleanup failures. |

[Latest snapshot checksums](records/20261016-v41/report-snapshots.sha256) and [previous snapshot checksums](records/20261016-v15/report-snapshots.sha256) identify the retained compressed files. Inspect them without altering the originals:

```sh
gzip -cd validation/DashboardBuildReports/records/20261016-v15/20261016T193222Z-LiveTestingErrors.md.gz
```

These snapshots are the published reports. Original reporting-host logs, TRX, coverage and failure JSON are not present; references to their host-local locations do not make them available here. In particular, the five old Servo failures have not been reproduced or resolved locally. The [read-only Servo investigation](records/20261016-v15/servo-readonly-investigation.json) preserves source-order hypotheses and the missing real-engine/trace prerequisites without claiming a cause.

## Independent root verification

The [root acceptance receipt](records/20261016-v15/root-verification/acceptance.json) records the completed independent verification and supersedes the historical triage's scheduled outcome. Root also compared all three published gzip contents byte-for-byte with their exact `git show commit:path` sources. The fix and report packet were pushed to `main` in unsigned commit `fb448e36`.

After the private Media helper's `in Rect` correction, root performed the strict Release/net10.0 Linux x64 Media build (zero warnings/errors, 19.43 seconds) and full Media suite (62/62, 2026-10-16 19:54:29–19:54:32 UTC). A missing-assets first consumer-build attempt was followed by targeted restore and a successful build; no tests executed before that retry. The frozen helper source SHA256 was `f3f6a4a08f291293452857d22b1d2c903d5af4e9b7657a7f64360f1dc9ef2a81`.

Retained root evidence:

- [Initial missing-assets build log](records/20261016-v15/root-verification/media-initial-assets-missing-build.log.gz), [targeted restore log](records/20261016-v15/root-verification/media-restore.log.gz) and [successful strict build log](records/20261016-v15/root-verification/media-build.log.gz).
- [Full Media run log](records/20261016-v15/root-verification/media-run.log.gz), [raw TRX](records/20261016-v15/root-verification/media.trx.gz) and [run times](records/20261016-v15/root-verification/times.tsv).
- [Fixed source and consumer SHA256 pins](records/20261016-v15/root-verification/fixed-source-and-consumer.sha256), [producer-copy hashes](records/20261016-v15/root-verification/producer-copy-sha256.txt), [1,009 before hashes](records/20261016-v15/root-verification/pinned-before.sha256) and [post-run restoration check](records/20261016-v15/root-verification/pinned-after-check.txt).

Hourly-v6 completed at 19:54:32.452 UTC with six suites passing 2,884/2,884 tests, two sample builds exiting zero and 1,009/1,009 runtime hashes restored. This local verification does not establish Windows/all-TFM solution or pack success, or fresh dashboard runtime behavior. The historical next eligible broad-suite/example start after that run was 20:54:33 UTC; the later hourly-v7 run supersedes this gate (next eligible 22:04:09 UTC).

The newest external report independently verifies the two PSH1003 corrections and package/dashboard recovery at `89efbf36`. It does not run the external Servo engine or the two original Windows fixture failures. Its tested source predates both Servo trace additions, so there is no new marker evidence. The original five engine failures remain open.

The latest user notice places the next external completion at approximately 01:29 UTC on October 17, superseding the earlier 00:30 estimate; publication may arrive later. The [22:37 UTC check](records/20261016-v65/check.json) found the report branch unchanged. The [guide](../../docs/runtime-build-reports.md#next-report-check) specifies read-only inspection and provenance retention. This record does not install background automation.
