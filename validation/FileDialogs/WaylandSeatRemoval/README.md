# Real Wayland seat removal driver

`run.sh` is an environment/evidence fixture for Fedora, not a replacement for
TUnit behavior tests. It starts Weston 15's RDP backend on **127.0.0.1**, with
an ephemeral TLS key/certificate, then connects an xfreerdp client displayed
on an authenticated Xvfb server with TCP disabled. Disconnect/reconnect destroys
and recreates Weston's RDP seat. A single persistent Wayland client must log
the original `wl_seat` registry global, its exact `global_remove`, and a
different replacement global after removal through `WAYLAND_DEBUG=1`. The log
does not label separate Wayland connections, so the wire-only mode requires a
single-connection client; the GTK test also checks its own display callbacks.

Run from the repository root on Windows:

```powershell
wsl -d RPF-Fedora45-Dev -- bash validation/FileDialogs/WaylandSeatRemoval/run.sh -- weston-terminal
```

Or on Fedora:

```bash
bash validation/FileDialogs/WaylandSeatRemoval/run.sh -- weston-terminal
```

Dependencies: `weston`, `weston-terminal`, `freerdp`, `xorg-x11-server-Xvfb`,
`xorg-x11-xauth`, `xdpyinfo`, `openssl`, Bash/coreutils/util-linux, iproute,
awk and grep. The isolation entry point requires `unshare`, `ip`, `readlink`,
and `mount`.
Package names can vary by Fedora release. No build is run by this fixture.

Set `RPF_SEAT_PORT` to select a different unused nonprivileged RDP port
(default 33991). Set `RPF_SEAT_EVIDENCE` to choose the retained log directory;
otherwise a private temporary evidence directory is printed on exit. TLS keys,
X cookies, runtime sockets and synchronization markers are transient; only
diagnostic logs and copies of marker files remain. Processes are started in
separate owned sessions; cleanup signals those process groups only.
Set `RPF_SEAT_RDP_LOG_LEVEL=TRACE` to capture FreeRDP input diagnostics instead
of the default `WARN`. Set `RPF_SEAT_XINPUT_TRACE=1` to run `xinput test-xi2
--root` on the fixture's private Xvfb display and retain its log; this requires
`xinput` and records synthetic input coordinates and key events.
Set `RPF_SEAT_WESTON_TRACE=1` to enable Weston's RDP backend logging in the
private evidence directory; the verbose log includes keyboard input codes.
For a persistent non-TUnit client, `RPF_SEAT_OBSERVE_SECONDS` can keep the
client running for up to 15 seconds after the replacement global arrives.

Every run enters fresh unprivileged user, network and mount namespaces. The
runner verifies that its network and mount namespace IDs differ from the caller,
brings up private loopback, mounts a private tmpfs on the existing real `/tmp`
directory, and creates `/tmp/.X11-unix` inside that mount before starting Xvfb
or connecting to X. This replaces WSLg's protected symlink privately and also
supports hosts without an existing X socket directory. The private network
hides ambient abstract X sockets; the private tmpfs hides filesystem sockets
without altering the host socket directory. Xvfb explicitly uses `-nopn` so a
missing transport is fatal. Every invocation enters `unshare`; there is no
external child-entry switch, and supplied parent-namespace variables are replaced
with IDs captured by the wrapper. Namespace
setup or verification failure stops the runner before any X connection or input;
`isolation.log` records caller and private namespace IDs. Both WSLg and regular
Fedora hosts must permit `unshare -Urnm` and loopback configuration within that
namespace. The fixture's RDP port exists only inside its private network.
Ambient files beneath `/tmp` are hidden from the client; keep the test binary,
inputs, and retained evidence elsewhere. Default evidence lives in `/var/tmp`,
and an explicit evidence path beneath `/tmp` is rejected. Private `/tmp` contents
disappear when the fixture's namespace exits.

The runtime is created explicitly beneath private `/tmp`, ignoring inherited
`TMPDIR`. Each FreeRDP process receives its own `HOME` and XDG data, state,
configuration, cache, runtime, and search directories inside that runtime.
Before proceeding, the runner verifies the live executable and those environment
values and retains only these paths in `rdp-*-environment.log`. A verification
failure stops the fixture before input. This scope does not change GTK's `HOME`.
The runner removes the old `rdp-pid` marker before disconnect and publishes the
replacement PID atomically only after environment verification. C# input setup
waits while that marker is absent, before opening X or submitting input; invalid
published markers and unexpected process failures remain errors.

## TUnit integration marker contract

Pass an already-built persistent client command after `--`. Set
`RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST=1` in the environment when that client
implements the marker contract. The driver creates a private empty
`/tmp/rpf-seat-test-XXXXXXXX` directory and exports its absolute path as
`RPF_SEAT_TEST_SYNC_DIR` to the client. The test writes:

1. `chooser-ready` after its chooser is blocked and callback subscriptions exist.
2. `seat-removed` after its real seat removal callback.
3. `seat-added` after its replacement seat callback.
4. `chooser-complete` after chooser cleanup.

The driver disconnects only after `chooser-ready`, reconnects only after both
the protocol removal event and `seat-removed`, and waits for `seat-added` and
`chooser-complete` after the replacement protocol global. Protocol waits are
bounded to 15 seconds and marker waits to 25 seconds; X readiness probes have
a separate one-second bound. The client
must remain alive until replacement is observed. Launch only the focused test
whose callbacks obey this contract; use TUnit assertions for behavior verification.
The driver creates fresh GTK data and state directories and requires the TUnit
process to exit successfully after writing `chooser-complete`.
After observing the replacement global, the driver writes `wire-reconnected`;
this is wire evidence only and does not imply GTK has bound that seat.

For the opt-in GTK chooser regression, build the focused test project first,
set `FOCUSED_TEST_DLL` to its absolute Linux output path, and run:

```bash
RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST=1 DOTNET_ROOT=/opt/rpf/dotnet \
  bash validation/FileDialogs/WaylandSeatRemoval/run.sh -- \
  /opt/rpf/dotnet/dotnet "$FOCUSED_TEST_DLL" \
  --treenode-filter '/*/*/FileDialogNativeTests/WaylandSeatRemovalAndReconnectWhileRootProbeIsBlocked' \
  --minimum-expected-tests 1 --zero-tests-policy strict --no-ansi --progress off
```

Set `RPF_RUN_WAYLAND_SEAT_REMOVAL_INPUT=1` as well to require an F8 press
attributed to the replacement seat on the original display. The runner sends
the key through its isolated FreeRDP/Xvfb client. This is synthetic input and
does not validate held keys or repeat. The stock Fedora GTK test still fails
before a replacement seat is available. With the private diagnostic build,
folder runs saw the replacement default seat but did not observe F8 before the
deadline. One instrumented run submitted 40 press/release attempts to the private
RDP client, while its Wayland log showed no keyboard enter or key event; GTK
also logged invalid-object criticals during cleanup. Whether focus or another
part of the input path caused the missing delivery remains under investigation.

On Fedora 45 with GTK 3.24.52 and Weston 15.0.1, this test failed in three runs:
the original GTK seat was removed and the replacement global arrived on the
wire, but GTK did not bind the replacement or emit `seat-added` before the
20-second deadline. GTK also logged invalid-seat criticals after removal. The
test remains failing when explicitly selected; it is not an expected-failure
or a skipped assertion. The default mode sends no keys and does not establish repeat behavior.
An independent minimal GTK window bound the initial seat and also did not bind
the replacement during a three-second observation. GTK source queues late seat
announcements but processes that queue during display initialization. A
fatal-critical backtrace identified GTK's tooltip idle query calling
`gdk_seat_get_pointer` without a valid default seat; the later keyboard criticals
have not been separately traced.

The `OpenFileDialog` regression was reproduced again at RPF commit `52480898e`
on Fedora 45 with .NET 11.0.0. The original seat was removed, but the client
exited at the test deadline before the `seat-added` callback marker; GTK logged
invalid-seat pointer and keyboard criticals. This run did not exercise
`OpenFolderDialog`, keyboard input, or recovery on a different display.

The separate `WaylandFolderSeatRemovalAndReconnectWhileRootProbeIsBlocked`
test runs the same scenario with `OpenFolderDialog`; use that test name in the
filter above. On Fedora 45 with GTK 3.24.52, Weston 15.0.1 and .NET 11.0.0 it
also failed: the original seat was removed and the GTK pump remained responsive,
but no replacement seat callback arrived before the deadline. GTK logged
invalid-seat keyboard criticals during cleanup. Its default mode sends no keys
and does not verify remapping or recovery.

The folder test was rerun after commit `a11bbd7c9` on Fedora 45 with .NET 11.0.0:
it again failed at the seat round-trip deadline before the `seat-added` marker,
and GTK logged invalid-seat keyboard criticals. This does not identify a safe
recovery strategy.

An isolated diagnostic build of upstream GTK 3.24.52 processed pending global
closures after a registry announcement once display selection initialization
had completed. With that private GTK/GDK build loaded only into the test client,
one run each of the unchanged folder and file same-display tests passed; the
loader trace confirmed the private libraries in the file run. Stock Fedora GTK
3.24.52 failed both controls after the development dependency updates. No GTK
critical appeared in the two diagnostic client logs. The private build also
differs from Fedora's packaged build, and this experiment does not address
closure reentrancy, removed globals, multiple seats, keyboard repeat, production
distribution or GTK criticals under other timing. It is evidence for further
investigation, not a supported RPF fix.

A same-source control built with the same Meson options but without the two-line
queue-processing change also failed the folder test; loader tracing confirmed
its private GTK and GDK libraries. In a separate diagnostic-build folder run
with `G_DEBUG=fatal-criticals` applied only to the client, GTK aborted during
seat removal at `gdk_seat_get_pointer` before the removal marker. Thus the earlier
passing test does not establish safe behavior during the no-seat interval.
The diagnostic change can also re-enter the closure list from a nested
`seat-added` callback and can process an already removed seat global; both
hazards must be addressed before considering an upstream-quality change.

A later private-build diagnostic additionally returned from GTK's two
pointer-based tooltip paths when the default seat or pointer was absent. The
folder test then passed once with client-only `G_DEBUG=fatal-criticals`; a file
test aborted on a missing-seat keyboard lookup. Allowing the existing Wayland
fallback keymap path when no default seat exists produced one strict passing
run of each test. These changes can drop tooltip queries and are not a complete
GTK fix: behavior when a seat lacks a pointer, timing, queued/repeated input,
closure reentrancy and removed globals still require dedicated verification.
One later file run with the same diagnostic build and fatal criticals aborted
during chooser cleanup with a GLib invalid-object critical. A subsequent run
under a debugger passed the test; the intermittent cleanup failure remains
unexplained and is not covered by the passing result.

A later input-enabled folder run under a debugger stopped at the invalid-object
critical in GTK's `_gtk_key_hash_free`, while disconnecting its stored keymap
signal during window teardown. A private experiment made the keyboard hash hold
a reference to that keymap until cleanup. Two strict folder runs then reached the
20-second input deadline without that critical, but still received no F8 event.
Source inspection found that making every key hash retain its keymap creates an
ownership cycle: GTK stores binding hashes in the keymap's own qdata with a
destroy callback, so the hash's reference prevents that keymap from finalizing
and releasing the hash. The private experiment therefore needs caller-specific
ownership or another lifecycle design; it is not a safe general fix.
A private Fedora lifecycle probe using real `GdkKeymap` subclasses and extracted
key-hash allocation and cleanup routines confirmed that cycle and checked a
borrowed binding hash alongside independently owned cache references. Four
TUnit cases passed with fatal criticals enabled; instrumented harnesses completed
10,000 iterations per ownership path under ASan, UBSan and LSan. System GTK and
GLib were not instrumented, and this simplified probe does not exercise actual
binding lists, cache replacement, native input or multi-display behavior. Its
retained evidence is `/home/rpf/gtk-keyhash-ownership-Mmfgkq/evidence.md`.
The window and menu key-hash caches also need to detect a replacement keymap;
they can otherwise keep the old mapping. GTK's temporary Wayland fallback keymap
is process-global, so its lifetime must also be checked across displays. Neither
replacement-layout behavior nor cross-display ownership is covered by the F8
tests.
On 26 November, a separate private GTK build used caller-owned keymaps for window
and menu caches, kept binding hashes borrowed, and made the fallback keymap
display-owned. Real GTK lifecycle probes passed five bounded cases, and the
private build passed held-F8 file and folder, held-Return folder, and multiseat
input runs; loader diagnostics confirmed the private GTK and GDK libraries for
the file and multiseat runs. These are synthetic input observations, not a
production fix. A full-library ASan/UBSan build exposed a GTK marshaller function
type mismatch and Wayland proxy leaks. Identical pristine-GTK controls showed
the same failures, so neither can be attributed to this candidate, but neither
has been fixed or suppressed. Different keyboard layouts, reentrant disposal,
and a sanitizer-clean complete chooser session remain unverified. Evidence is
under `/home/rpf/gtk-real-keycache-OyjfhZ` and the matching
`/var/tmp/rpf-real-keycache-*-20261126` run directories.
This is evidence for an ownership hypothesis, not proof that all keymap users or
seat lifetimes are correct. The isolated RDP client's X11 focus does not prove
that the Wayland chooser has keyboard focus; the captured replacement pointer
entered the chooser, but no pointer button or keyboard-enter event was observed.
An opt-in, text-redacted widget snapshot of the controlled folder fixture found
a mapped native file-list tree and no mapped title bar. It does not itself
establish a safe click target or keyboard focus.
A guarded empty-list activation probe was then attempted with the private GTK
build. The folder run refused to click because the required loaded-folder and
empty-selection state was not established at that point. The file control also
refused to click because pointer calibration computed a target outside the
private Weston host. Neither run sent F8; these failures are inconclusive about
whether pointer activation would restore keyboard focus.
After waiting for the exact fixture folder and stable native selection, both
file and folder probes again refused an out-of-bounds correction. The file
run recorded target `(596,420)`, last submitted host point `(552,440)` and
observed chooser point `(6,70)`; its Wayland log showed delayed pointer motion.
The calibration currently has no per-move acknowledgment, so the evidence is
consistent with stale observations but does not establish their cause. No click
or F8 was submitted in either run.
The subsequent single-move probe waited for exact fixture readiness and checked
both GTK and private-X coordinates before clicking. Its folder run timed out:
X reported the submitted point `(596,379)`, while GTK still reported `(640,400)`.
The replacement pointer's initial Wayland motion arrived after the move was
submitted. No click or F8 was sent; RDP/Wayland readiness remains unverified.
In a later run the test first witnessed a pointer on the replacement seat inside
the chooser, then submitted one move. X reported the intended `(596,379)` point
over the verified RDP host, but GTK continued to report `(640,400)` and the
test timed out without clicking. This does not establish whether FreeRDP,
Weston, or GTK failed to deliver the movement.
The file-dialog control also timed out after X reported its requested
`(596,420)` while GTK remained at `(640,400)`; it likewise sent no click or F8.
With private-X `xinput test-xi2 --root` and FreeRDP TRACE enabled, another
folder run recorded an XInput raw motion for the submitted `(596,379)` but no
FreeRDP motion-handler trace at that point; FreeRDP did trace its initial
`(640,400)` motion. The root observer does not prove which window received an
XI motion or whether FreeRDP discarded a core event. FreeRDP's `input_skip`
debug label alone is not a skipped-event indication: it logs before checking
connection and suspension state.
In a separate keyboard-only run without the focus-click gate, the test submitted
39 F8 press/release pairs. The private XInput observer recorded 39 raw pairs and
FreeRDP traced 39 X11 press/release pairs while connected and not suspended.
Weston's RDP backend logged all 39 press/release pairs and processed them while
the peer was activated, but the Wayland log showed no replacement-keyboard enter
or key event. This does not establish the compositor's keyboard focus.

A later diagnostic first attempted to use the existing pointer position only if
GTK and the private X server agreed and the pointer was over the empty file-list
content. That guard did not submit a click. The subsequent single move again
reached `(596,379)` in X while GTK remained at `(640,400)`; the test timed out
without sending F8, so that run did not establish whether the click could restore focus.

After adding a bounded wait for the existing position to settle, one folder and
one file run with the private diagnostic GTK build passed with
`G_DEBUG=fatal-criticals`. Each clicked the verified empty list at `(640,400)`
without moving the pointer, preserved the fixture folder and selection, observed
a replacement `wl_keyboard.enter`, and received an F8 press and release in GTK.
The stock Fedora GTK folder control still timed out before `seat-added`, so this
does not establish a production fix or validate the diagnostic GTK changes.
Held keys and repeat cancellation were not exercised by these two runs.

Set `RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_KEY=1` with the removal test to exercise a
held F8 across the disconnect; this mode requires `xdotool` and enables the
replacement input and empty-list focus probes. The runner waits for the chooser
to observe an original-seat press and repeat from one held submission before it
disconnects the first RDP client. It releases the key on the private X server
after that client exits and during failure cleanup. The test checks a 250 ms
drain, a 750 ms quiet interval before reconnecting, and another 750 ms quiet
interval after replacement focus, then requires a fresh F8 press and release.

On Fedora 45, one folder and one file held-key run passed using the private
diagnostic GTK build with fatal criticals enabled. Each observed six original
F8 presses, no early chooser-observed release, no stale F8 during the checked
intervals, and fresh replacement-seat press and release. The stock GTK folder
control failed before replacement `seat-added`, with GDK criticals. These finite
windows do not prove every repeat timer was cancelled; F8 does not test Return
acceptance or physical hotplug, and a recycled native identity can limit stale
event attribution after fresh input. The diagnostic GTK build is not a fix.

For the folder test, `RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_RETURN=1` selects a
held Return and enables the held-key mode. During blocked startup the fixture
clears and verifies the GTK child focus; after startup completes it focuses the
folder accept button, waits, and sends exactly one fresh Return pair. A Fedora
run using the private diagnostic GTK build passed with fatal criticals enabled:
the chooser observed four original presses, no stale events in the checked
intervals, and accepted the expected folder after the fresh pair. The stock GTK
control failed before replacement `seat-added`. With the original Cancel focus
left intact, Return closed the chooser as a cancellation before seat removal;
that control does not demonstrate premature acceptance. This tests the internal
GTK backend with synthetic input, not the public WPF behavior or physical devices.

Source review of GTK 3.24.52 found that the display processes its deferred seat
closures during initialization, but late registry announcements only enqueue
them. The diagnostic change processes them later; it is not safe to ship as-is:
its callback can reenter while the current closure is still queued, removed globals
are not cancelled from that queue, and retaining the fallback keymap does not
update existing key caches to the replacement keyboard. RPF cannot invoke the
private GTK queue through a supported public API. A corrected GTK backend or a
different dialog backend needs separate implementation and verification for a
live dialog to survive full seat replacement.

A separate, more defensive private GDK prototype unlinks closures before
callbacks, guards nested drains, cancels pending removed globals, and checks seat
identity at bind time. Three Fedora TUnit scenarios using the extracted queue
functions, real GLib, and a small display/binding shim passed for nested queue
mutation, removal before a dependency arrives, and stale-seat rejection. A
folder reconnect smoke test also passed using that prototype GDK with the earlier
diagnostic GTK library. The shim is not a GTK/Wayland integration test: display
disposal during callbacks, real callback ordering, dependency replacement, and
multiple seats remain unverified. Seven shim scenarios, including queue mutation,
pending disposal and registry-ID reuse, subsequently passed 10,000 iterations each
under Clang address, undefined-behavior and leak sanitizers. Those checks do not
instrument a complete GTK/Wayland session. This prototype is not part of RPF.

A separate Fedora diagnostic used real GDK with a minimal private Wayland server
and TUnit assertions. It announced a seat, removed it before required globals
arrived, then announced two live seats. The prototype did not bind the removed
seat and added both live seats; an actual nested registry dispatch during the
first `seat-added` callback did not recursively invoke the second callback. An
unmodified GDK control added neither late seat. The fixture supplied no seat
capabilities and did not map a chooser, send input, or exercise finalization or
dependency removal. It uses the earlier private GTK changes and does not make
the prototype a production fix.

The same private protocol fixture also removed an already-bound seat during a
nested dispatch. Its prototype run observed two nonrecursive `seat-added`
callbacks, a nested `seat-removed` callback, and one remaining seat with fatal
criticals enabled. The unmodified control did not bind a seat and therefore could
not exercise that removal. Display disposal during callbacks, broader dependency
replacement, and memory instrumentation of the native GTK library remain open.

A later private fixture also withdrew and reannounced the data-device manager
during a nested `seat-added` callback. The prototype processed the replacement
and added both live seats without a recursive added callback; the TUnit fixture
passed with fatal criticals enabled. The pristine control did not bind a seat,
so it could not trigger that nested case. This does not validate resource
destruction, display disposal, or a complete compositor session.

The test-only remap experiment can be run with the same command by selecting
`WaylandSeatRemapWhileRootProbeIsBlocked` and adding both
`RPF_RUN_WAYLAND_SEAT_REMAP_TEST=1` and
`RPF_RUN_WAYLAND_SEAT_REMAP_RESTORE=1`. In this experiment `seat-added` means
the chooser has moved to a new display and its folder has been restored; it
does not represent a `seat-added` signal on the original display. On Fedora 45,
multiple runs passed with no skips after explicitly restoring the initial folder,
including one that first required GTK to report the configured folder. Set
`RPF_RUN_WAYLAND_SEAT_REMAP_FOLDER=1` to exercise `OpenFolderDialog`; one run
also passed with its root selection restored.
Direct remapping without the restoration flag failed: the chooser's current
folder changed from the original temporary directory to null. GTK emitted
invalid-seat criticals in the initial restoration runs too. Those file-dialog
runs had no selected items, and the folder run covered only the root selection. These tests
send no keyboard input and do not verify owner, transient parent, concurrent
GTK users, callback ordering or blocked display-opening behavior. They are not
production recovery and do not resolve the failing reconnect regression.

To probe input after the screen move, additionally set
`RPF_RUN_WAYLAND_SEAT_REMAP_INPUT=1`. The isolated runner identifies its
loopback FreeRDP process, and the test sends F8 through its private Xvfb
connection. It waits for the remapped GTK window to receive that key before
cancellation. This is synthetic input forwarded over RDP, not physical input;
the test does not establish owner, selection, repeat, or production recovery
parity.

On Fedora 45, this input probe passed for an unselected file chooser, a folder
chooser, one selected file, and an experimentally restored two-file selection.
Later folder and restored two-file runs checked their captured selection again
after F8 delivery and passed. The runs still logged
GTK invalid-seat criticals and GLib object criticals during cleanup. These
results do not establish that the remap is safe for production.

To require a nonempty file selection, run the remap experiment with
`RPF_RUN_WAYLAND_SEAT_REMAP_SELECTED_FILE=1` and the restoration flag, without
the folder-dialog flag. The test creates a local file, requests its selection,
and waits until GTK reports that exact selection before allowing disconnection.
Two Fedora 45 runs retained the selected file after remapping and explicit folder
restoration; an unselected control also passed. Both selected runs initially
observed a null folder after the screen change. This verifies one selected file
only; actual keyboard input and owner behavior remain unverified.

Set `RPF_RUN_WAYLAND_SEAT_REMAP_MULTIPLE_FILES=1` instead of the single-file
flag to select both files in a private folder before disconnecting. Two Fedora
45 runs reached the remap with both files selected, restored the folder, and
then reported only the first selected file. The preservation assertion fails
and the runner exits nonzero; this is an unresolved experiment, not an expected
failure or a production recovery. A single-file control passed with the same
test build. Initial attempts using successive `select_filename` requests lost
the first selection before disconnection, so the two-file setup uses GTK's
select-all operation and verifies both names before the seat is removed.

Set `RPF_RUN_WAYLAND_SEAT_REMAP_SEQUENTIAL=1` with the multiple-files and
folder-restoration flags to request each missing file separately after remapping,
waiting for GTK to report the previous request. On Fedora 45 this failed: GTK
reported the first requested file, then dropped it when selecting the second.
The focused test records that loss and does not send the optional key. This is
an unsuppressed experiment, not a production recovery.

For the test-only selection restoration experiment, additionally set
`RPF_RUN_WAYLAND_SEAT_REMAP_RESTORE_SELECTION=1`. The fixture adds a third,
unselected file and confirms the two-file subset before disconnecting. After
restoring the folder it selects the visible files, removes names absent from
the captured selection, and requires the exact original ordered selection.
Two Fedora 45 runs passed with the third file excluded. This temporarily selects
other visible files and may emit selection notifications; asynchronous loading,
filters, hidden files, reentrant callbacks and concurrent changes are not
verified. It is not a production-safe restoration or a fix for the original
same-display reconnect failure. Without this flag the two-file regression still
fails and remains unsuppressed.

Verified on Fedora 45 WSL, Weston 15.0.1: the weston-terminal process observed
`global(18, "wl_seat", 7)`, `global_remove(18)`, then
`global(19, "wl_seat", 7)` without restart. This establishes real protocol seat
turnover only; it does not establish GTK chooser correctness, physical input
hotplug behavior, Windows behavior or macOS behavior.
