#!/usr/bin/env bash
# Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
# Licensed under the MIT license; see LICENSE in the repository root.
# Runs a command as a normal user under private KDE/Wayland, X11 and D-Bus services.
set -euo pipefail
if [[ $EUID -eq 0 ]]; then
  echo 'Run Linux tests as a normal user; root bypasses file-permission contracts.' >&2
  exit 2
fi
if [[ -f ${RPF_TEST_ENV:-$HOME/rpf-env.sh} ]]; then
  source "${RPF_TEST_ENV:-$HOME/rpf-env.sh}"
fi
# Never inherit a desktop/user-manager bus: it may be stale after WSL startup,
# and sharing it would defeat isolation even when it happens to be reachable.
if [[ ${RPF_TEST_PRIVATE_DBUS:-0} != 1 ]]; then
  exec dbus-run-session -- env RPF_TEST_PRIVATE_DBUS=1 bash "$0" "$@"
fi
umask 077
log_root=${RPF_TEST_LOG_ROOT:-$HOME/rpf-session-logs}
mkdir -p "$log_root"
session=$(mktemp -d "$log_root/session-XXXXXX")
export XDG_RUNTIME_DIR=$session/runtime
mkdir -m 700 "$XDG_RUNTIME_DIR"
export WAYLAND_DISPLAY=rpf-test-wayland
export GALLIUM_DRIVER=llvmpipe
export LIBGL_ALWAYS_SOFTWARE=1
export EGL_PLATFORM=surfaceless
export GDK_BACKEND=x11
compositor=${RPF_TEST_COMPOSITOR:-kwin}
case "$compositor" in
  kwin)
    QT_QPA_PLATFORM=offscreen kwin_wayland --virtual --width 1280 --height 720 \
      --socket "$WAYLAND_DISPLAY" --no-lockscreen --no-global-shortcuts --no-kactivities \
      >"$session/compositor.log" 2>&1 &
    ;;
  weston)
    weston --backend=headless --renderer=pixman --socket="$WAYLAND_DISPLAY" --idle-time=0 \
      >"$session/compositor.log" 2>&1 &
    ;;
  *) echo "Unknown test compositor: $compositor" >&2; exit 2 ;;
esac
compositor_pid=$!
# WSLg owns /tmp/.X11-unix. Use Linux abstract sockets for the private X server.
# Keep the test server stable between short-lived clients. Its default reset on
# last-client disconnect can race the following XCB/Vulkan connection.
Xvfb -displayfd 3 -screen 0 1280x720x24 -nolisten unix -nolisten tcp -noreset \
  3>"$session/x-display" >"$session/xvfb.log" 2>&1 &
xvfb_pid=$!
cleanup() {
  kill "$compositor_pid" "$xvfb_pid" 2>/dev/null || true
  wait "$compositor_pid" "$xvfb_pid" 2>/dev/null || true
}
trap cleanup EXIT
ready=false
for attempt in $(seq 1 300); do
  if ! kill -0 "$compositor_pid" "$xvfb_pid" 2>/dev/null; then
    tail -n 40 "$session/compositor.log" "$session/xvfb.log" >&2
    exit 1
  fi
  if [[ -S $XDG_RUNTIME_DIR/$WAYLAND_DISPLAY && -s $session/x-display ]]; then
    export DISPLAY=":$(cat "$session/x-display")"
    if xdpyinfo >/dev/null 2>&1; then ready=true; break; fi
  fi
  sleep 0.1
done
if [[ $ready != true ]]; then
  echo "Native session startup timed out; logs: $session" >&2
  exit 1
fi
wayland-info >"$session/wayland-info.txt" 2>&1
xdpyinfo >"$session/xdpyinfo.txt"
dbus-update-activation-environment DISPLAY WAYLAND_DISPLAY XDG_RUNTIME_DIR
dbus-send --session --print-reply --dest=org.freedesktop.DBus \
  / org.freedesktop.DBus.ListNames >"$session/dbus.txt"
echo "RPF Linux session: $compositor; logs: $session"
result=0
if [[ $# -gt 0 ]]; then "$@" || result=$?; fi
if ! kill -0 "$compositor_pid" "$xvfb_pid" 2>/dev/null; then
  echo "Native session exited during testing; logs preserved: $session" >&2
  if [[ $result -eq 0 ]]; then result=1; fi
fi
exit "$result"
