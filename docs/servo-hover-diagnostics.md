# Servo scaled-input and initial-hover diagnostics

`LogicalInputHitsCssTargetAtDeviceScale` exercises the real Servo provider at device scales 1 and 2. On an original transition timeout, the test adds a bounded host trace and one failure-only JavaScript snapshot. The trace is intended to show the ordering of fixture setup, public load/frame notifications, explicit backend pumps, and the existing hover/click/wheel predicates. It does not establish a native cause by itself.

## Failure record

The timeout exception message contains one JSON object with the prefix `SERVO_SCALED_INPUT_TRACE `. A successful run emits no trace. The snapshot is attempted only after the original transition deadline has expired; snapshot failure is recorded by exception type, and the original transition remains failed. The snapshot cannot make the test pass.

The record contains:

- `Test`, framework and target framework, process and owner-thread IDs, requested scale, logical and requested device viewport, and logical and expected device pointer coordinates.
- `Phase`, `StopwatchFrequency`, trace start, original wait start and failure timestamps, plus `ExplicitBackendPumps`, `LoadCompletedEvents`, `FrameChangedEvents`, and total public notification count.
- `Milestones`, the first and last public notifications, and the most recent explicit pump boundaries. Each observation has a monotonic timestamp, phase, host operation, boundary, explicit pump count, event counts, and whether a cached frame and its dimensions exist.
- `Scope`, which explains that cached frame and public event observations do not establish hit-test readiness; existing synchronous script predicates can pump internally, and those native pumps are not visible here.
- `CursorObservation`, which records that the backend exposes no cursor notification/state API. The JavaScript `cssCursor` field is the target's computed style after timeout, not a native cursor event.
- Snapshot phase and start/end timestamps, the 4,096-character bound, snapshot text when available, and `SnapshotErrorType` when evaluation fails.

Milestones, first events, last events, and last explicit pumps are each independently bounded to 32 observations. Event totals include omitted entries. The snapshot text is truncated to 4,096 characters. Timestamps use the monotonic Stopwatch clock and must be interpreted with `StopwatchFrequency`; they are host observation times, not native event-delivery times.

The post-timeout JavaScript diagnostic reads device pixel ratio, viewport, target bounds and hit test at (60,60), mouse/click/wheel counters and payload coordinates, document readiness/focus/active element, hover state, computed cursor style, and DOM time. It runs only once the original wait has timed out. The backend's existing script-evaluation timeout is five seconds; this additional observation may progress native state and therefore is not a snapshot of the exact instant the original predicate failed.

## Preserved test behavior and evidence limits

The trace wraps the existing scenario. The 128-by-128 logical viewport, requested scale, 30-second per-transition deadline, predicates, input sequence, and explicit pump/yield loop remain as authored. It adds no initial pointer move, retry, pump, wait, or assertion. In particular, the existing initial move is still sent once after focus, and the trace's passive observations do not invoke scripts, send input, or pump the backend. The original assertion expectations remain pointer and wheel coordinates (60,60), line delta -3, line mode, requested DPR, and handled wheel input.

The test's own fixture diagnostic script is used only on timeout. Its `bounds` and `hit` values can show geometry and hit testing at the later snapshot time; they do not establish that the target was ready when the original initial pointer move was sent. A frame or `LoadCompleted` notification likewise does not establish hit-test readiness. Snapshot evaluation can advance native state after failure, so compare it with event and pump ordering rather than treating it as the failure-time state.

The pinned `source-v3` hashes are recorded in [`source-v3-before.sha256`](../validation/ServoHoverDiagnostics/records/root-v17/source-v3-before.sha256.gz); [`source-v3-after-check.txt`](../validation/ServoHoverDiagnostics/records/root-v17/source-v3-after-check.txt.gz) reports both popup test files and both scaled-input trace files unchanged after the source pin. [`tests-v3-build.log`](../validation/ServoHoverDiagnostics/records/root-v17/tests-v3-build.log.gz) records a successful Release/net10.0 build with zero warnings and errors in 26.25 seconds. This verifies compilation only. No native Servo test ran. The original five Servo failures remain unresolved: two popup-completion failures and three initial-hover failures.

## Using the next real-engine report

When a real-engine run fails either scaled-input case, retain the complete host test log and TRX (or equivalent raw result) with the marker line, rather than copying only the JSON. Record the tested source commit/tree, exact test command, host and OS, runtime/SDK and target framework, engine binary/version, and outcome alongside it. Include the scale and correlate the marker with the corresponding test attempt. Preserve the original failure and exception; the trace is diagnostic evidence, not a changed pass criterion.

Read the trace's initial fixture milestones and load/frame notifications against the existing focus and single initial-move boundary, then follow explicit pump boundaries and event counts through the original hover, click, and wheel waits. Use the snapshot's bounds, hit, DOM coordinates, hover and readiness fields as post-timeout observations. If no marker is present, check whether the test passed, failed before entering its timeout path, or whether the host omitted error output; absence alone does not show that no failure occurred. Keep source and host provenance, and compare with this repository's evidence before drawing conclusions. The trace can narrow observed ordering but cannot distinguish all native causes or prove a product defect versus a fixture interaction.

The retained external build and Servo observations, including the unresolved five failures and their evidence limits, are tracked in [runtime build reports](runtime-build-reports.md).
