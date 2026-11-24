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
`xorg-x11-xauth`, `xdpyinfo`, `openssl`, Bash/coreutils/util-linux, awk and grep.
Package names can vary by Fedora release. No build is run by this fixture.

Set `RPF_SEAT_PORT` to select a different unused nonprivileged RDP port
(default 33991). Set `RPF_SEAT_EVIDENCE` to choose the retained log directory;
otherwise a private temporary evidence directory is printed on exit. TLS keys,
X cookies, runtime sockets and synchronization markers are transient; only
diagnostic logs and copies of marker files remain. Processes are started in
separate owned sessions; cleanup signals those process groups only.
For a persistent non-TUnit client, `RPF_SEAT_OBSERVE_SECONDS` can keep the
client running for up to 15 seconds after the replacement global arrives.

For WSLg, the script enters an unprivileged user/mount namespace and mounts a
private X socket directory over `/tmp/.X11-unix`. This does not alter WSLg's
host socket directory. The host must permit `unshare -Ur -m`. Regular Fedora
with a normal X socket directory does not need this wrapper.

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

On Fedora 45 with GTK 3.24.52 and Weston 15.0.1, this test failed in three runs:
the original GTK seat was removed and the replacement global arrived on the
wire, but GTK did not bind the replacement or emit `seat-added` before the
20-second deadline. GTK also logged invalid-seat criticals after removal. The
test remains failing when explicitly selected; it is not an expected-failure
or a skipped assertion. It sends no keys and does not establish repeat behavior.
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
invalid-seat keyboard criticals during cleanup. This test likewise sends no keys
and does not verify remapping or recovery.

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
