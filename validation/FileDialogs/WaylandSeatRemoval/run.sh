#!/usr/bin/env bash
# Evidence driver only. Behavioral assertions belong in the TUnit suite.
set -Eeuo pipefail
umask 077
# WSLg owns the shared pathname X socket directory. Use a private mount in an
# unprivileged namespace; never modify that shared directory on the host.
if [[ -L /tmp/.X11-unix && ${RPF_SEAT_PRIVATE_X:-0} != 1 ]]; then
    exec unshare -Ur -m bash -c 'mount -t tmpfs -o mode=1777 tmpfs /tmp/.X11-unix; export RPF_SEAT_PRIVATE_X=1; exec bash "$@"' bash "$0" "$@"
fi
if [[ ${1:-} == -- ]]; then shift; fi
if (($# == 0)); then set -- weston-terminal; fi
if [[ ${RPF_RUN_WAYLAND_SEAT_REMAP_INPUT:-0} == 1 && ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} != 1 ]]; then
    echo 'RPF_RUN_WAYLAND_SEAT_REMAP_INPUT requires RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST=1.' >&2
    exit 2
fi
for executable in weston Xvfb xfreerdp xauth openssl awk timeout xdpyinfo setsid ps; do
    command -v "$executable" >/dev/null || { echo "Missing: $executable" >&2; exit 2; }
done
evidence=${RPF_SEAT_EVIDENCE:-$(mktemp -d "${TMPDIR:-/tmp}/rpf-seat-evidence.XXXXXXXX")}
mkdir -p "$evidence"
evidence=$(realpath "$evidence")
port=${RPF_SEAT_PORT:-33991}
[[ $port =~ ^[0-9]+$ ]] && ((port > 1024 && port < 65536)) || exit 2
observe_seconds=${RPF_SEAT_OBSERVE_SECONDS:-0}
[[ $observe_seconds =~ ^[0-9]+$ ]] && ((observe_seconds <= 15)) || exit 2
runtime= sync_dir= data_dir= state_dir= config_dir= cache_dir=
weston_pid= client_pid= rdp_pid= xvfb_pid=
group_exists() {
    ps -eo sid=,pgid=,stat= 2>/dev/null | awk -v id="$1" '$1 == id && $2 == id && $3 !~ /^Z/ { found=1 } END { exit !found }'
}
stop() {
    local pid=${1:-}
    [[ -n $pid ]] || return 0
    if group_exists "$pid"; then
        kill -TERM -- "-$pid" 2>/dev/null || true
        for ((i=0; i<50; i++)); do group_exists "$pid" || break; sleep .1; done
        if group_exists "$pid"; then kill -KILL -- "-$pid" 2>/dev/null || true; fi
    fi
    wait "$pid" 2>/dev/null || true
}
cleanup() {
    local result=$?
    trap - EXIT
    stop "$rdp_pid"; stop "$client_pid"; stop "$weston_pid"; stop "$xvfb_pid"
    if [[ -n $runtime ]]; then rm -rf -- "$runtime"; fi
    if [[ -n $sync_dir ]]; then
        cp -a "$sync_dir" "$evidence/markers"
        rm -rf -- "$sync_dir"
    fi
    for dir in "$data_dir" "$state_dir" "$config_dir" "$cache_dir"; do
        if [[ -n $dir ]]; then rm -rf -- "$dir"; fi
    done
    echo "Evidence: $evidence (exit $result)"
    exit "$result"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
runtime=$(mktemp -d "${TMPDIR:-/tmp}/rpf-seat-runtime.XXXXXXXX")
export XDG_RUNTIME_DIR=$runtime WAYLAND_DISPLAY=rpf-seat
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} == 1 ]]; then
    export TMPDIR=/tmp GDK_BACKEND=wayland GSETTINGS_BACKEND=memory
    data_dir=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    state_dir=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    config_dir=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    cache_dir=$(mktemp -d /tmp/rpf-dialog-test-XXXXXXXX)
    sync_dir=$(mktemp -d /tmp/rpf-seat-test-XXXXXXXX)
    export RPF_SEAT_TEST_SYNC_DIR=$sync_dir
fi
fail() { echo "$*" | tee -a "$evidence/result.txt" >&2; exit 1; }
await() {
    local description=$1; shift
    for ((attempt=0; attempt<150; attempt++)); do
        "$@" && return 0
        [[ -z $weston_pid ]] || kill -0 "$weston_pid" 2>/dev/null || fail 'Weston exited'
        sleep .1
    done
    fail "Timed out: $description"
}
await_marker() {
    local description=$1 marker=$2
    for ((attempt=0; attempt<250; attempt++)); do
        [[ -f $marker ]] && return 0
        kill -0 "$weston_pid" 2>/dev/null || fail 'Weston exited'
        kill -0 "$client_pid" 2>/dev/null || fail "Client exited before $description; see client.log"
        sleep .1
    done
    fail "Timed out: $description"
}
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=localhost \
    -keyout "$runtime/key.pem" -out "$runtime/cert.pem" >"$evidence/tls.log" 2>&1
export XAUTHORITY=$runtime/Xauthority
touch "$XAUTHORITY"
# Wildcard-family cookie also authorizes Linux's private abstract X socket.
cookie=$(openssl rand -hex 16)
display_number=$((200 + RANDOM % 30000))
export DISPLAY=:$display_number
xauth -f "$XAUTHORITY" add "$DISPLAY" MIT-MAGIC-COOKIE-1 "$cookie"
xauth -f "$XAUTHORITY" nlist | sed 's/^..../ffff/' >"$runtime/cookie"
xauth -f "$XAUTHORITY" nmerge "$runtime/cookie"
# -displayfd requires every socket transport; WSLg may disallow the pathname
# socket. -pn permits the authenticated abstract socket, with TCP disabled.
setsid Xvfb "$DISPLAY" -pn -screen 0 1280x800x24 -nolisten tcp -auth "$XAUTHORITY" \
    >"$evidence/xvfb.log" 2>&1 &
xvfb_pid=$!
x_ready() { kill -0 "$xvfb_pid" 2>/dev/null && timeout 1 xdpyinfo >/dev/null 2>&1; }
await 'authenticated X display' x_ready
setsid weston --backend=rdp --renderer=pixman --shell=kiosk-shell.so --no-config \
    --socket="$WAYLAND_DISPLAY" --address=127.0.0.1 --port="$port" \
    --rdp-tls-key="$runtime/key.pem" --rdp-tls-cert="$runtime/cert.pem" \
    >"$evidence/weston.log" 2>&1 &
weston_pid=$!
await 'Wayland socket' test -S "$runtime/$WAYLAND_DISPLAY"
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} == 1 ]]; then
    export XDG_DATA_HOME=$data_dir XDG_STATE_HOME=$state_dir XDG_CONFIG_HOME=$config_dir XDG_CACHE_HOME=$cache_dir
fi
connect() {
    mkdir -p "$runtime/rdp-data" "$runtime/rdp-state" "$runtime/rdp-config" "$runtime/rdp-cache"
    env XDG_DATA_HOME="$runtime/rdp-data" XDG_STATE_HOME="$runtime/rdp-state" \
        XDG_CONFIG_HOME="$runtime/rdp-config" XDG_CACHE_HOME="$runtime/rdp-cache" \
        setsid xfreerdp /v:127.0.0.1:"$port" /u:rpf-seat /d:WORKGROUP /p:fixture /cert:ignore /sec:tls /size:1024x768 \
        /log-level:WARN >"$evidence/rdp-$1.log" 2>&1 &
    rdp_pid=$!
}
connect first
rdp_ready() { grep -q 'convert_rdp_keyboard_to_xkb_rule_names' "$evidence/weston.log"; }
await 'initial RDP seat initialization' rdp_ready
WAYLAND_DEBUG=1 setsid "$@" >"$evidence/client.log" 2>&1 &
client_pid=$!
seat() { awk '/wl_registry.*[.]global\(/ && /"wl_seat"/ { s=$0; sub(/.*global\(/,"",s); sub(/,.*/,"",s); gsub(/ /,"",s); print s; exit }' "$evidence/client.log"; }
has_seat() { [[ -n $(seat) ]]; }
await 'initial seat global' has_seat
initial=$(seat)
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} == 1 ]]; then
    await_marker 'chooser-ready marker' "$RPF_SEAT_TEST_SYNC_DIR/chooser-ready"
fi
kill -0 "$client_pid" || fail 'Client exited before seat removal'
stop "$rdp_pid"; rdp_pid=
removed() { grep -Eq "wl_registry.*[.]global_remove\\($initial\\)" "$evidence/client.log"; }
await "global_remove($initial)" removed
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} == 1 ]]; then
    await_marker 'seat-removed callback marker' "$RPF_SEAT_TEST_SYNC_DIR/seat-removed"
fi
kill -0 "$client_pid" || fail 'Client exited after seat removal'
connect second
if [[ ${RPF_RUN_WAYLAND_SEAT_REMAP_INPUT:-0} == 1 ]]; then
    printf '%s\n' "$rdp_pid" > "$RPF_SEAT_TEST_SYNC_DIR/rdp-pid"
fi
replacement() {
    awk -v old="$initial" 'index($0, "global_remove(" old ")") { removed=1; next } removed && /wl_registry.*[.]global\(/ && /"wl_seat"/ { s=$0; sub(/.*global\(/,"",s); sub(/,.*/,"",s); gsub(/ /,"",s); if(s != old) found=1 } END { exit !found }' "$evidence/client.log"
}
await 'replacement seat global' replacement
observed_client_pid=$client_pid
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} == 1 ]]; then
    : > "$RPF_SEAT_TEST_SYNC_DIR/wire-reconnected"
    await_marker 'seat-added callback marker' "$RPF_SEAT_TEST_SYNC_DIR/seat-added"
    await_marker 'chooser-complete marker' "$RPF_SEAT_TEST_SYNC_DIR/chooser-complete"
    client_exited() { ! kill -0 "$client_pid" 2>/dev/null; }
    await 'TUnit process exit' client_exited
    if ! wait "$client_pid"; then
        fail 'TUnit process failed after completing the chooser'
    fi
else
    kill -0 "$client_pid" || fail 'Client exited after replacement'
    for ((i=0; i<observe_seconds*10; i++)); do
        kill -0 "$client_pid" 2>/dev/null || fail 'Client exited during observation'
        sleep .1
    done
fi
{
    echo "PASS: persistent client PID $observed_client_pid observed seat $initial removal and a replacement seat."
    printf 'Client command:'; printf ' %q' "$@"; printf '\n'
    weston --version
    grep -E 'wl_registry.*[.](global|global_remove)\(' "$evidence/client.log" | grep -E 'wl_seat|global_remove'
} | tee "$evidence/result.txt"
