# GTK Wayland multiseat observer

`run-multiseat.sh` starts isolated Weston RDP, Xvfb, and separate FreeRDP
clients. An opt-in TUnit observer opens a real GTK Wayland display, retains the
initial `GdkSeat`, and observes a second seat appear and disappear while the
first remains. A third seat then appears. It checks the exact callback count,
seat identities, display seat list, default seat and a 250 ms observation
interval. The runner correlates the Wayland proxy ID obtained from each GTK seat
with its registry bind, then verifies the second global's removal and that no
removal of the initial global is logged. The three global IDs must differ.

Build `validation/FileDialogs/FocusedTests/FocusedTests.csproj` for Linux first,
then run, substituting the absolute path of the built DLL:

```bash
DOTNET_ROOT=/opt/rpf/dotnet bash validation/FileDialogs/WaylandSeatRemoval/run-multiseat.sh -- \
  /opt/rpf/dotnet/dotnet "$FOCUSED_TEST_DLL" \
  --treenode-filter '/*/*/FileDialogNativeTests/WaylandMultiseatReplacementPreservesExistingSeat' \
  --minimum-expected-tests 1 --zero-tests-policy strict --no-ansi --progress off
```

Dependencies match `run.sh`. The isolation entry point requires
`unshare`, `ip`, `readlink`, and `mount`, and always creates fresh user, network,
and mount namespaces. It verifies that the network and mount namespace IDs differ
from the caller, brings up the private loopback interface, mounts a private tmpfs
on the existing real `/tmp` directory, and creates `/tmp/.X11-unix` inside that
mount before starting Xvfb or making an X connection. Network
isolation hides ambient abstract X sockets; the private mount hides filesystem X
sockets. This privately replaces WSLg's protected symlink and also supports
hosts without an existing X socket directory.
Xvfb explicitly uses `-nopn` so missing transports are fatal. Every invocation
enters `unshare`; supplied parent-namespace variables are replaced with freshly
captured IDs, and there is no external child-entry switch.
If namespace setup or verification fails, the
runner stops before connecting to X or sending input. `isolation.log` records the
caller and private namespace IDs. Both runners require this mechanism; their
behavioral test results remain separate.

Ambient `/tmp` files are hidden from the client. Keep binaries and inputs outside
`/tmp`; retained evidence defaults to `/var/tmp`, and explicit evidence paths
under `/tmp` are rejected. Private `/tmp` contents disappear with the namespace.

Each FreeRDP process receives its own `HOME` and XDG data, state, configuration,
cache, runtime, and search directories beneath the private runner runtime. The
runner checks the live process executable and those environment values before
proceeding, retaining only those path values in `rdp-*-environment.log`. A
verification failure stops the fixture before input. This environment applies
only to FreeRDP; the GTK client's `HOME` is unchanged.

The default loopback
RDP port is 33992 and can be changed using `RPF_MULTISEAT_PORT`; set
`RPF_MULTISEAT_EVIDENCE` for retained logs. `RPF_MULTISEAT_FATAL_CRITICALS=1`
enables fatal GTK/GLib criticals only in the test client. For an experimental
private GTK build, `RPF_MULTISEAT_GTK_LIBDIR` sets the client-only library path;
`RPF_MULTISEAT_TRACE_LOADER=1` records loader diagnostics in the client log.

On Fedora 45, stock GTK 3.24.52 received the second seat global on the wire but
did not emit `seat-added` before the test's 15-second deadline; the TUnit test
and driver failed. One run with a private diagnostic GTK build and client-only
fatal criticals passed, including identity correlation. This is not a production
fix or proof of correctness for that build.

The test retains references to observed seat objects so their addresses cannot
be recycled during identity checks. Those references may delay finalization or
repeat cleanup. The default mode exercises callbacks and display-list identity;
it does not prove input usability, repeat cancellation, object finalization,
reentrant callback safety, removal before dependency arrival, or dialog behavior.

Set `RPF_MULTISEAT_INPUT=1` to additionally send a fresh F8 press and release
through the original RDP client at each of four stages: before the second seat,
with both seats, after removing the second, and after adding its replacement.
The observer requires each GTK event's device to belong to the retained original
seat. This mode requires `xdotool` and validates the private client window and
process before focusing it. One Fedora run with the private diagnostic GTK build
passed all four input stages with fatal criticals enabled. The stock control
still failed before the second seat callback. This does not establish pointer,
repeat, finalization or chooser behavior, or a production fix.
