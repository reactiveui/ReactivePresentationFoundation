# Dispatcher Yield/shutdown validation — 2026-10-17

The root-run v920 composed actor is frozen at
`/tmp/dispatcher-style-v918-actor`; `actor-before.sha256` identifies all 27 files.
The correctly rooted post-run comparison verifies all 27 unchanged hashes. The
raw capsule retains the earlier wrong-working-directory check as historical
failure, rather than treating it as an actor mutation.

| Gate | Result |
| --- | --- |
| Yield focused runtime, .NET 10.0.13 Linux | 4 passed; process exit 0 |
| Shutdown focused runtime, .NET 10.0.13 Linux | 19 passed; process exit 0 |
| Yield selected executable coverage | 22/22 lines, 4/4 branches (100% each) |
| Shutdown changed executable coverage | 54/55 lines (98.18%), 30/30 branches (100%) |
| Unchanged genuine-reference binary callers | Both actual process exits 0 |
| Complete v943 metadata comparator | Both pass with actual process exit 0; builds zero warnings/errors |
| Strict product builds, .NET 8/9/10/11 | All four pass, zero warnings/errors |

Coverage receipts define exact source hashes and line ranges; neither denominator
is a repository-wide coverage claim. The shutdown changed-lines manifest and diff
are retained. Callers were compiled against Microsoft.WindowsDesktop.App.Ref
10.0.13, then executed through the isolated WindowsBase facade and implementation.
Their receipts establish Linux managed execution, not execution of genuine WPF
native bodies. Yield missing-facade and missing-implementation controls each
exit 134 with the expected FileNotFoundException naming the absent WindowsBase
or RPF.WindowsBase assembly; the original host leaves these failures unhandled.
These are expected binding rejection controls, not product runtime failures.

The original raw-render metadata comparison failed and is preserved. The v930
comparator compile failure is also preserved. The corrected v932 comparator established the semantic comparison. The latest
v943 comparator also checks method implementation flags, calling conventions,
defaults, required/optional modifiers and property accessor metadata. Both scopes
retain passing mutation controls for nullable context/value equivalence and
reference-nullability differences, parameter names, extra public members, type
and implementation flags, parameter defaults and required return modifiers. It uses
typed attribute arguments and effective nullable semantics while still printing
raw nullable encoding. All nine selected Yield rows are semantically exact.
Lifecycle comparison preserves 19 baseline declarations; the current selected
surface has 28 rows against 27 genuine rows; nine existing declaration differences are
explicitly reported, not relabeled matches. The lifecycle baseline remains the
pre-V886 actor documented in the harness README.

Strict product builds pass with zero warnings/errors on .NET 8 (v933), .NET 9
and 11 (v935), and .NET 10 (v912). The earlier net8 compiler exit 137 / MSB6006
resource failure and net9 v933 NETSDK1005 target-selection failure are retained
as superseded attempts. Broad managed regression admission remains pending root
completion; no result is inferred from a running log.

`raw.tar.xz` contains focused logs, receipts, reports, exact validation harness
sources, actual actor Dispatcher sources and source hashes. Product and caller
binaries are omitted; their identities are retained as SHA-256 manifests. The
capsule excludes the unrelated large await-test build tree. `SHA256SUMS` verifies
the capsule; `raw-files.sha256` verifies its extracted payload. This is a scoped
managed compatibility record; see the [behavior guide](../../dispatcher-yield-shutdown.md)
for the intentional cleanup deviation and remaining boundaries.

The [final unload-phase follow-up](../dispatcher-unload-phase-2026-10-17/README.md)
records a later actor's Started/Finished pending-unload fallback, focused tests,
changed-line coverage and six-module PDB/source proof. This dossier's v943
metadata and earlier four-framework build receipts retain their original actor
scope. The pre-fix broad v988 run was accidentally launched twice and overlapped;
it is rejected as a clean broad pass. Broad admission remains pending.
