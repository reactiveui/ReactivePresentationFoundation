# WaylandSeatRemoval

Checks what a GTK file chooser does when a Wayland seat disappears and returns.
A **seat** is one set of keyboard and pointer in Wayland, the Linux display system.

`run.sh` removes and restores the seat of a private Weston server.
`run-multiseat.sh` adds and removes a second seat while the first stays.

## Run it

Build `validation/FileDialogs/FocusedTests/FocusedTests.csproj` first. Then pass the test command after `--`.

```sh
RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST=1 bash validation/FileDialogs/WaylandSeatRemoval/run.sh -- \
  dotnet "$FOCUSED_TEST_DLL" \
  --treenode-filter '/*/*/FileDialogNativeTests/WaylandSeatRemovalAndReconnectWhileRootProbeIsBlocked'

bash validation/FileDialogs/WaylandSeatRemoval/run-multiseat.sh -- \
  dotnet "$FOCUSED_TEST_DLL" \
  --treenode-filter '/*/*/FileDialogNativeTests/WaylandMultiseatReplacementPreservesExistingSeat'
```

Both scripts run inside new user, network and mount namespaces, and refuse to continue without them.
They print the folder that holds their logs. Read the script for the `RPF_SEAT_*` and `RPF_MULTISEAT_*` options.

A failure means GTK or the dialog did not handle the seat change.

You need Linux with `unshare`, `ip`, Weston, FreeRDP, Xvfb, `xauth` and `openssl`.
Key input options also need `xdotool`.
