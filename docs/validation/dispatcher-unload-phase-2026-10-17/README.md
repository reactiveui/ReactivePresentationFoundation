# Dispatcher unload phase integration — 2026-10-17

This follow-up records the final v1007 actor with the two executable-line
`FrameworkElement.Lifecycle.cs` correction. Closing or detaching a host from a
`ShutdownStarted` handler can queue an unload after the dispatcher captured that
event's invocation list, while `HasShutdownStarted` is still false. The weak,
versioned pending-unload callback now also subscribes to `ShutdownFinished`.
Retirement removes both subscriptions, so a captured stale callback cannot unload
a reconnected element or keep its tree alive.

| Gate | Result |
| --- | --- |
| DispatcherWindowLifetimeTests, .NET 10.0.13 Linux | 14 passed |
| PendingUnloadShutdownTests, same runtime | 7 passed |
| Culture-aware Media3D formatting regression, same runtime | 1 passed |
| Bounded child receipts | All three exit 0; no timeout |
| Changed executable coverage | 2/2 lines (100%); 0 branches (N/A) |
| Final actor identity and retained PDB documents | Six modules and 1,001 source documents verified |
| Frozen runner comparison after execution | All manifest entries pass |
| Updated strict .NET 8/9/11 product builds | All pass; zero warnings/errors |
| .NET 10 final-source presentation test build | Pass; zero warnings/errors |

The new window test closes inside Started. The Media3D regression uses the
canonical culture-specific formatting expectation. Three WindowsBase test-style
corrections and the rejected initial presentation test-build diagnostics are
separate from the two-line product correction. The retained baseline, product
diff, coverage scope and source hash define the coverage claim; neither the
1,001 source checks nor the focused tests establish repository-wide coverage.
The existing Yield/shutdown dossier retains its earlier actor's metadata and
four-framework build results; those results are not relabeled as new-actor builds.

The broad v988 batch is explicitly rejected as a clean regression receipt.
Two accidental launches overlapped at 13:24:23–13:24:58 UTC. Its pre-fix reports
contain six failures (four presentation, two media). Raw launcher diagnostics,
the overlap note and the orchestration script with nonblocking `flock` are
retained. Passing subsets of that overlapping batch do not constitute a clean
broad pass. Broad managed regression admission remains pending.

`raw.tar.xz` contains focused logs, reports, launcher receipts, exact coverage and
identity tool sources, test sources, actor/runner SHA-256 identities, and all
1,001 numbered source documents used by the six-module PDB proof. The complete
identity receipt records DLL/PDB hashes, MVIDs, PDB identities and source hashes.
No DLL/PDB files or symlinks are included. Original absolute paths inside receipts
are provenance, not dependencies on binary links. The source proof and runtime
receipts refer to the same frozen final actor; no fresh execution is implied by
archiving them. `SHA256SUMS` verifies the capsule and manifest; after extraction,
run `sha256sum -c raw-files.sha256` from the extracted `raw` directory.

See the [shutdown guide](../../dispatcher-shutdown.md),
[composed behavior guide](../../dispatcher-yield-shutdown.md), and
[earlier Yield/shutdown evidence](../dispatcher-yield-shutdown-2026-10-17/README.md).
This establishes the focused Linux managed slice; Windows native behavior and
complete Dispatcher compatibility remain outside the claim.
