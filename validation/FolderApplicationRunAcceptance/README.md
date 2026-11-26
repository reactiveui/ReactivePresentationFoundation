# Positive folder acceptance inside Application.Run

This Linux-only TUnit probe records RPF behavior. It does not assert that the
observations establish WPF parity; compare the separate WPF 11 oracle first.
Run exactly one test per fresh process because the application and Linux
presentation services have process lifetime state.

`RPF_APP_RUN_OWNED=owned` supplies a shown real `Window` backed by
`RPF.Platform.PlatformWpfWindow`; `ownerless` uses `ShowDialog()`. A GLib timer
is registered on the GTK worker before shutdown. It requests one folder
selection, observes chooser sensitivity and the selected path on a later turn,
queues `InvokeShutdown`, then sends exactly one native Accept only after that
call returns. It never uses generic GTK dispatcher invocation after shutdown.
The response signal, callback count/thread/access, shutdown flags, names/result,
owner close events, and lifecycle order are recorded. No keyboard/seat changes
or retries are used. GLib timer cleanup uses its thread-safe source registry.

On Fedora 45 WSL2, SDK 11.0.100 and runtime 11.0.0, against fresh source at
`07a66b11a401bf368b3f5c2d34c2d1e28b77ca09`, each of these runs passed one case
with zero skips:

| GTK backend | Ownership | TUnit duration |
|---|---|---:|
| X11 | ownerless | 5.285 s |
| X11 | owned | 5.762 s |
| Wayland | ownerless | 5.245 s |
| Wayland | owned | 6.424 s |

All four observed one submission, one native response, one FolderOk callback
on caller thread 17 with dispatcher access, `HasShutdownStarted=true` and
`HasShutdownFinished=false` both after InvokeShutdown and inside FolderOk,
result true and the expected SELECTED path. Both owned runs recorded a live
PlatformWpfWindow and no Closing/Closed events. The exact lifecycle was
`show,shutdown-enter,started,shutdown-return,submit,folder-ok,dialog-return,finished,run-return`.
Native transient-parent protocol behavior was not independently asserted.
X11 used Xvfb for GTK and private Weston for RPF's Wayland window backend;
Wayland used private headless Weston. Existing GTK diagnostics are retained.
The test's uniquely named temporary folder tree is retained for diagnosis.

The isolated strict build succeeded with zero warnings/errors. The initial
analyzer failures are preserved, without suppressions, in
`/home/rpf/apprun-positive-07a/build.log` and `build2.log`; final build is
`build3.log`. Runtime traces, reports and coverage are in the four backend-mode
subdirectories under that root. Fresh source/PDB checks and runtime DLL hashes
are in `provenance.log` and `runtime-hashes.txt`. Native libraries and the
installed SDK/runtime were reused; all referenced RPF managed projects were
built from this checkout. No previous package-cohort overlay was used.

The local replay helpers are `C:/Temp/apprun-positive-build3.sh`,
`C:/Temp/apprun-positive-run.sh` (arguments: backend, ownership), and
`C:/Temp/apprun-positive-provenance.sh`. They preserve all outputs and must not
be replaced with cleanup scripts. The test itself requires
`RPF_ACCEPTANCE_TRACE` for a persistent phase journal; its TUnit output also
contains the final JSON observation.

## Bounded failure-path revision

An independent review found that the original tick budget began only after a
chooser was found, and that canceling before shutdown had been requested could
leave the OnExplicitShutdown application running. The revised driver starts a
monotonic 30-second deadline at registration, checks it before chooser discovery,
and also arms an independent TimeProvider watchdog. A failure queues a GTK idle
abort and explicitly requests Application.Shutdown(1) on the caller if dispatcher
shutdown has not started. Driver disposal retires both GLib sources and the
managed timer on setup and run exit paths. This runtime cleanup does not remove
any filesystem outputs or diagnostic trees.

`ForcedDeadlineStopsApplication` uses a three-second deadline. Run a fresh
process with `RPF_APP_RUN_FORCE_FAILURE=missing-chooser` to omit presentation,
or `not-ready` to present a chooser that the driver refuses to accept. The
control requires the expected timeout to remain recorded, Application.Run to
return, the caller to join, all timers to stop, zero submissions/callbacks, and
failure-to-run-return cleanup under five seconds. The absent chooser returns
no dialog result; the readiness timeout returns false. These expected failures
are controls and do not convert a positive acceptance timeout into a pass.

Both X11 ownerless controls passed with no skips. Missing-chooser cleanup took
0.0197945 seconds (7.455 seconds overall); not-ready cleanup took 0.0205278
seconds (7.396 seconds overall). Each recorded application exit code 1 and test
host exit code 0. Their evidence directories end in
`control-missing-chooser-vCZ1k4` and `control-not-ready-xxdqPo`.

After the fix, all four positive runs passed again, one case each without skips:
X11 ownerless 5.376 seconds, X11 owned 5.968 seconds, Wayland ownerless 5.005
seconds, and Wayland owned 5.834 seconds. Their original one-submit, response,
callback, affinity, flags, selection, result and lifecycle assertions are
unchanged. Summaries and paths are in `matrix-after-deadline-fix.log`.

The final revised strict build is `build6.log`: zero warnings/errors, 15.38
seconds. Intermediate analyzer failures remain in `build4.log` and `build5.log`;
no suppression was added. Post-revision provenance is recorded separately in
`provenance-after-deadline-fix.log` and `runtime-hashes-after-deadline-fix.txt`.
The earlier runs and original provenance files remain intact. Local replay
helpers for this revision are `C:/Temp/apprun-positive-build6.sh`,
`C:/Temp/apprun-failure-run.sh` (backend, ownership, forced mode), and
`C:/Temp/apprun-bounded-provenance.sh`. The external process deadline remains
80 seconds for a native operation that cannot cooperate with managed cleanup.
## Late-visibility cancellation control

A subsequent review identified that a one-shot abort could miss a chooser that
became visible later. Cancellation is now retained as a 50ms GTK timer until
the modal caller unwinds and driver disposal removes the source. A poll with no
visible chooser does not consume the cancellation request.

`RPF_APP_RUN_FORCE_FAILURE=late-presentation` installs a show-emission hook in
this one isolated process. On the GTK thread, it holds the real chooser's native
widget visibility false until one second after the three-second deadline, then
shows it. A destroy observer clears the borrowed widget; driver disposal removes
the hook and timer. This uses the documented
[GObject emission-hook API](https://docs.gtk.org/gobject/func.signal_add_emission_hook.html)
and [GLib timeout API](https://docs.gtk.org/glib/func.timeout_add.html), with GTK
widget operations confined to the worker running its main context. The control
requires visibility held, visibility released after the deadline, an abort miss,
a later native cancellation, and the existing bounded caller/application cleanup.
It models delayed native visibility/remapping, not delayed object construction.

The X11 ownerless control passed one case with zero skips in 8.739 seconds:
18 abort polls missed the hidden chooser, then one cancellation closed it after
late visibility. Cleanup took 1.044678 seconds; the original timeout remained
recorded, Application.Run returned exit code 1, the caller joined, and timers and
hook were retired. No CRITICAL/WARNING/ERROR lines occurred in its test.log.
Evidence is `x11-ownerless-control-late-presentation-2X2BlL`.

On the same final binary, the narrowly required regressions also passed without
skips: missing chooser 7.625 seconds (`control-missing-chooser-RVLoBa`), blocked
readiness 7.485 seconds (`control-not-ready-uVU1f9`), and positive Wayland owned
acceptance 6.050 seconds (`wayland-owned-SjRjxZ`). Other positive matrix results
above are retained as prior evidence; this revision did not repeat the full
matrix. Wayland late visibility itself remains untested.

The final build is build8.log, zero warnings/errors in 15.51 seconds. Build7.log
retains its four corrected style findings; no suppression or product change was
made. Current provenance and runtime hashes are recorded separately in
provenance-after-late-fix.log and runtime-hashes-after-late-fix.txt. No filesystem
cleanup occurred. The external 80-second process bound remains the fallback for
native operations that cannot cooperate with cancellation. The show hook is a
fixture-only control; this result is not a general GTK remapping safety claim.