#!/usr/bin/env bash
# Run under dbus-run-session and xvfb-run from the repository root.
set -euo pipefail
assembly=${1:?Supply the built RPF.Platform.Linux.Tests.dll}
export TMPDIR=/tmp GDK_BACKEND=wayland GSETTINGS_BACKEND=memory NO_AT_BRIDGE=1
export RPF_WAYLAND_DIALOG_OWNER_TESTS=1
unset WAYLAND_DISPLAY
XDG_RUNTIME_DIR=$(mktemp -d /tmp/rpf-wayland-XXXXXXXX)
export XDG_RUNTIME_DIR
weston --backend=x11-backend.so --use-pixman --no-config --socket=rpf-owner --idle-time=0 >"$XDG_RUNTIME_DIR/weston.log" 2>&1 &
pid=$!
trap 'kill "$pid" 2>/dev/null || true; wait "$pid" || true' EXIT
export WAYLAND_DISPLAY=rpf-owner
for ((attempt=0; attempt<100; attempt++)); do
    if wayland-info >"$XDG_RUNTIME_DIR/globals" 2>/dev/null; then break; fi
    if ! kill -0 "$pid" 2>/dev/null; then break; fi
    sleep 0.1
done
if ! grep -q 'xdg_wm_base' "$XDG_RUNTIME_DIR/globals"; then
    cat "$XDG_RUNTIME_DIR/weston.log"
    exit 1
fi
if grep -Eq 'zxdg_(exporter|importer)_v[12]' "$XDG_RUNTIME_DIR/globals"; then
    echo 'This fixture needs a compositor without xdg-foreign.' >&2
    exit 1
fi
unset DISPLAY
for method in OwnedChooserCanBeCancelled OwnedChooserRemainsOpenAfterExitAllFrames; do
    XDG_DATA_HOME=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    XDG_STATE_HOME=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    XDG_CONFIG_HOME=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    XDG_CACHE_HOME=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    export XDG_DATA_HOME XDG_STATE_HOME XDG_CONFIG_HOME XDG_CACHE_HOME
    results="$XDG_RUNTIME_DIR/$method"
    timeout -k 8s 90s dotnet "$assembly" \
        --treenode-filter "/*/*/WaylandGtkDialogOwnerTests/$method" \
        --minimum-expected-tests 1 --zero-tests-policy strict --report-trx --results-directory "$results"
    grep -q 'outcome="Passed"' "$results"/*.trx
    if grep -q 'outcome="NotExecuted"' "$results"/*.trx; then exit 1; fi
done
