# Servo popup pending-close diagnostics

`WindowCloseCompletesPendingChildEvaluation` now emits a bounded trace when its existing fixture or assertion fails. The trace is intended to show the public ordering around enqueue, the parent's synchronous `popup.close()` evaluation, explicit parent/child pumps, closure notification, and the original `child.IsClosed` predicate. It does not establish a native cause by itself.

## Failure record

The test writes one JSON object to the test error output with the prefix `SERVO_POPUP_PENDING_CLOSE_TRACE `. The same JSON is attached to the original exception under `ServoPopupPendingCloseTrace` (`Exception.Data`). A successful run emits no trace. The original exception is rethrown after the failure record is attempted.

The record contains:

- `Test`, a per-run `Run` token, and run-qualified `ParentLifecycle` and `ChildLifecycle` labels. These are diagnostic labels; no native window identifier is exposed.
- Runtime and target framework, process ID, `StopwatchFrequency` and `StartedTimestamp`, the fixture viewport, and device-scale context.
- `TotalObservations` and `TaskStateNames`, plus `First`, `Transitions` and `Last` observation arrays. Each observation has a sequence number, monotonic Stopwatch timestamp, phase, original pump iteration (or `-1` outside the loop), managed thread ID, public task status, and nullable parent/child `IsClosed` snapshots.
- `ResultKind` and `ResultNumber` when the evaluation completed successfully, and `TaskFailures` with public exception type names when the task faulted.
- `ObservationScope`, which records that close evaluation pumps internally and that the trace cannot see individual native pumps.

Phases bracket enqueue, the synchronous parent close evaluation, each explicit pump, closure notifications, the close predicate, fixture cleanup, and assertion/failure handling. For explicit pumps, the post-pump phase is captured in `finally`, including when `Pump()` throws.

Retention is bounded: at most 128 observations from the beginning, 128 from the end, and the first 32 observed task/parent/child state changes. `TotalObservations` counts omitted observations too. Timestamps use the monotonic Stopwatch clock and must be interpreted with `StopwatchFrequency`; sequence numbers provide local ordering. Trace collection reads public snapshots and does not call `Pump()` itself.

## Preserved test behavior and evidence limits

The trace wraps the existing test. The 30-second deadline, parent-then-child pump order, closed-state predicate, and 10 ms sleep interval are unchanged. It adds no pump, retry, scenario wait, or assertion, and does not alter the expected `ObjectDisposedException` assertion. Synchronous close may itself pump native work, so the trace only brackets that evaluation and cannot expose its internal operations. Completion timestamps are observations at the instrumentation boundaries, not native event timestamps.

The pinned `source-v3` hashes are recorded in [`source-v3-before.sha256`](../validation/ServoPopupDiagnostics/records/root-v17/source-v3-before.sha256.gz); [`source-v3-after-check.txt`](../validation/ServoPopupDiagnostics/records/root-v17/source-v3-after-check.txt.gz) reports both popup test files and the two scaled-input trace files unchanged. [`tests-v3-build.log`](../validation/ServoPopupDiagnostics/records/root-v17/tests-v3-build.log.gz) records a successful Release/net10.0 build with zero warnings and errors in 26.25 seconds. This verifies compilation only. No native Servo test was executed, so the original popup failure remains unresolved and the trace has not yet been observed on a real-engine host.

## Using the next real-engine report

When a real-engine run fails this test, retain the complete host test log and TRX (or equivalent raw result) with the marker line, rather than copying only the JSON. Record the tested source commit/tree, exact test command, host and OS, runtime/SDK and target framework, engine binary/version, and test outcome alongside it. Match the marker's `Run` token and lifecycle labels if the host output contains multiple attempts. Preserve the report's original failure and exception; the trace is diagnostic evidence, not a changed pass criterion.

Read the `after-enqueue` task status against the parent-close brackets, then follow task and closure-state transitions through each parent/child pump pair and the final predicate. If no marker is present, check whether the test passed, failed before entering its trace catch, or whether the host omitted error output; absence alone does not show that no failure occurred. Keep the report's source and host provenance, and compare with this repository's evidence before drawing conclusions. A trace can narrow the observed ordering but cannot distinguish all native causes or prove a product defect versus a fixture interaction.
