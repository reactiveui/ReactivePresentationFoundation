#!/usr/bin/env bash
# Runs only the opt-in managed-capture fixture under a private, input-free compositor.
set -euo pipefail
artifacts=${1:?Pass the isolated artifacts directory from dotnet build --artifacts-path}
results=${2:?Pass a results directory}
mkdir -p "$results"
export XDG_RUNTIME_DIR
XDG_RUNTIME_DIR=$(mktemp -d /tmp/rpf-capture-runtime.XXXXXX)
chmod 700 "$XDG_RUNTIME_DIR"
export WAYLAND_DISPLAY=rpf-managed-capture
export RPF_TEST_WAYLAND_CAPTURE=1
weston --backend=headless --renderer=pixman --fake-seat --socket="$WAYLAND_DISPLAY" \
  --idle-time=0 --log="$results/weston.log" >"$results/weston-console.log" 2>&1 &
compositor=$!
cleanup() {
  kill "$compositor" 2>/dev/null || true
  wait "$compositor" 2>/dev/null || true
  rmdir "$XDG_RUNTIME_DIR" 2>/dev/null || true
}
trap cleanup EXIT
for attempt in {1..100}; do
  [[ -S "$XDG_RUNTIME_DIR/$WAYLAND_DISPLAY" ]] && break
  kill -0 "$compositor"
  sleep 0.05
done
[[ -S "$XDG_RUNTIME_DIR/$WAYLAND_DISPLAY" ]]
dotnet "$artifacts/bin/Wayland/debug/RPF.Platform.Linux.Tests.dll" \
  --results-directory "$results" --report-trx --coverage --coverage-output-format cobertura
