#!/usr/bin/env bash
# Evidence driver only. Behavioral assertions belong in the TUnit suite.
set -Eeuo pipefail
umask 077
if [[ ${1:-} == --rpf-namespace-child ]]; then
    echo 'The internal child entry point is unsupported; refusing X connections or input.' >&2
    exit 2
fi
for executable in unshare ip readlink mount; do
    command -v "$executable" >/dev/null || { echo "Missing isolation dependency: $executable" >&2; exit 2; }
done
# Capture these values on every invocation; caller-supplied parent values are ignored.
RPF_SEAT_PARENT_NETNS=$(readlink /proc/self/ns/net)
RPF_SEAT_PARENT_MNTNS=$(readlink /proc/self/ns/mnt)
export RPF_SEAT_PARENT_NETNS RPF_SEAT_PARENT_MNTNS

# Export the fixture body to the new namespace instead of exposing a script
# child-entry switch that could skip unshare or private mount setup.
rpf_seat_fixture() {
set -Eeuo pipefail
umask 077
current_netns=$(readlink /proc/self/ns/net)
current_mntns=$(readlink /proc/self/ns/mnt)
[[ -n ${RPF_SEAT_PARENT_NETNS:-} && $current_netns != "$RPF_SEAT_PARENT_NETNS" &&
   -n ${RPF_SEAT_PARENT_MNTNS:-} && $current_mntns != "$RPF_SEAT_PARENT_MNTNS" ]] || {
    echo 'Private network and mount namespaces were not established; refusing X connections or input.' >&2; exit 2;
}
# Abstract X sockets are isolated by the network namespace. A private /tmp
# also replaces WSLg's protected X socket symlink with a real private directory.
ip link set lo up
[[ -d /tmp && ! -L /tmp ]] || { echo 'A real /tmp mount point is required; refusing X connections or input.' >&2; exit 2; }
mount -t tmpfs -o mode=1777 tmpfs /tmp
mkdir -m 1777 /tmp/.X11-unix
if [[ ${1:-} == -- ]]; then shift; fi
if (($# == 0)); then set -- weston-terminal; fi
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_RETURN:-0} == 1 ]]; then
    export RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_KEY=1
    export RPF_SEAT_TEST_RETURN_CLEAR_CANCEL_FOCUS=${RPF_SEAT_TEST_RETURN_CLEAR_CANCEL_FOCUS:-1}
fi
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_KEY:-0} == 1 ]]; then
    [[ ${RPF_RUN_WAYLAND_SEAT_REMAP_TEST:-0} != 1 ]] || { echo 'Held-key mode requires the same-display removal test.' >&2; exit 2; }
    export RPF_RUN_WAYLAND_SEAT_REMOVAL_INPUT=1 RPF_SEAT_TEST_FOCUS_EMPTY_LIST=1
    command -v xdotool >/dev/null || { echo 'Missing: xdotool' >&2; exit 2; }
fi
if [[ ( ${RPF_RUN_WAYLAND_SEAT_REMAP_INPUT:-0} == 1 || ${RPF_RUN_WAYLAND_SEAT_REMOVAL_INPUT:-0} == 1 ) && ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} != 1 ]]; then
    echo 'RDP input requires RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST=1.' >&2
    exit 2
fi
for executable in weston Xvfb xfreerdp xauth openssl awk timeout xdpyinfo setsid ps tr; do
    command -v "$executable" >/dev/null || { echo "Missing: $executable" >&2; exit 2; }
done
evidence=${RPF_SEAT_EVIDENCE:-$(mktemp -d /var/tmp/rpf-seat-evidence.XXXXXXXX)}
mkdir -p "$evidence"
evidence=$(realpath "$evidence")
[[ $evidence != /tmp && $evidence != /tmp/* ]] || { echo 'Retained evidence must be outside the disposable /tmp namespace.' >&2; exit 2; }
printf 'parent_netns=%s\nprivate_netns=%s\nparent_mntns=%s\nprivate_mntns=%s\n' \
    "$RPF_SEAT_PARENT_NETNS" "$current_netns" "$RPF_SEAT_PARENT_MNTNS" "$current_mntns" >"$evidence/isolation.log"
port=${RPF_SEAT_PORT:-33991}
[[ $port =~ ^[0-9]+$ ]] && ((port > 1024 && port < 65536)) || exit 2
rdp_log_level=${RPF_SEAT_RDP_LOG_LEVEL:-WARN}
[[ $rdp_log_level == WARN || $rdp_log_level == TRACE ]] || exit 2
observe_seconds=${RPF_SEAT_OBSERVE_SECONDS:-0}
[[ $observe_seconds =~ ^[0-9]+$ ]] && ((observe_seconds <= 15)) || exit 2
runtime= sync_dir= data_dir= state_dir= config_dir= cache_dir=
weston_pid= client_pid= rdp_pid= xvfb_pid=
xinput_pid=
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
    stop "$rdp_pid"
    release_held_key || true
    stop "$client_pid"; stop "$weston_pid"; stop "$xinput_pid"; stop "$xvfb_pid"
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
release_held_key() {
    if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_KEY:-0} == 1 && -n $xvfb_pid ]]; then
        local key=F8
        if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_RETURN:-0} == 1 ]]; then key=Return; fi
        timeout 2 xdotool keyup "$key" || return 1
    fi
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
runtime=$(mktemp -d /tmp/rpf-seat-runtime.XXXXXXXX)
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
# Both local transports are isolated; require Xvfb to establish them normally.
setsid Xvfb "$DISPLAY" -nopn -screen 0 1280x800x24 -nolisten tcp -auth "$XAUTHORITY" \
    >"$evidence/xvfb.log" 2>&1 &
xvfb_pid=$!
x_ready() { kill -0 "$xvfb_pid" 2>/dev/null && timeout 1 xdpyinfo >/dev/null 2>&1; }
await 'authenticated X display' x_ready
if [[ ${RPF_SEAT_XINPUT_TRACE:-0} == 1 ]]; then
    command -v xinput >/dev/null || fail 'Missing: xinput'
    setsid stdbuf -oL -eL xinput test-xi2 --root >"$evidence/xinput.log" 2>&1 &
    xinput_pid=$!
fi
weston_log_args=()
if [[ ${RPF_SEAT_WESTON_TRACE:-0} == 1 ]]; then
    weston_log_args+=(--logger-scopes=log,rdp-backend,rdp-backend-verbose)
fi
setsid weston --backend=rdp --renderer=pixman --shell=kiosk-shell.so --no-config \
    --socket="$WAYLAND_DISPLAY" --address=127.0.0.1 --port="$port" \
    "${weston_log_args[@]}" \
    --rdp-tls-key="$runtime/key.pem" --rdp-tls-cert="$runtime/cert.pem" \
    >"$evidence/weston.log" 2>&1 &
weston_pid=$!
await 'Wayland socket' test -S "$runtime/$WAYLAND_DISPLAY"
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} == 1 ]]; then
    export XDG_DATA_HOME=$data_dir XDG_STATE_HOME=$state_dir XDG_CONFIG_HOME=$config_dir XDG_CACHE_HOME=$cache_dir
fi
rdp_environment_matches() {
    local pid=$1 executable=$2 snapshot=$3 actual expected
    shift 3
    actual=$(readlink "/proc/$pid/exe") || return 1
    [[ $actual == "$executable" ]] || return 1
    tr '\0' '\n' <"/proc/$pid/environ" | grep -E '^(HOME|XDG_(DATA_HOME|STATE_HOME|CONFIG_HOME|CACHE_HOME|RUNTIME_DIR|DATA_DIRS|CONFIG_DIRS))=' >"$snapshot" || return 1
    for expected in "$@"; do grep -Fxq -- "$expected" "$snapshot" || return 1; done
}
connect() {
    local root=$runtime/rdp-$1 executable
    local -a private_env=("HOME=$root/home" "XDG_DATA_HOME=$root/data" "XDG_STATE_HOME=$root/state" "XDG_CONFIG_HOME=$root/config" "XDG_CACHE_HOME=$root/cache" "XDG_RUNTIME_DIR=$root/runtime" "XDG_DATA_DIRS=$root/data" "XDG_CONFIG_DIRS=$root/config")
    mkdir -p "$root/home" "$root/data" "$root/state" "$root/config" "$root/cache" "$root/runtime"
    executable=$(readlink -f "$(command -v xfreerdp)")
    env "${private_env[@]}" setsid xfreerdp /v:127.0.0.1:"$port" /u:rpf-seat /d:WORKGROUP /p:fixture /cert:ignore /sec:tls /size:1024x768 \
        /log-level:"$rdp_log_level" >"$evidence/rdp-$1.log" 2>&1 &
    rdp_pid=$!
    await 'private FreeRDP environment' rdp_environment_matches "$rdp_pid" "$executable" "$evidence/rdp-$1-environment.log" "${private_env[@]}"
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
    if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_KEY:-0} == 1 ]]; then
        printf '%s\n' "$rdp_pid" > "$RPF_SEAT_TEST_SYNC_DIR/rdp-pid.tmp"
        mv -- "$RPF_SEAT_TEST_SYNC_DIR/rdp-pid.tmp" "$RPF_SEAT_TEST_SYNC_DIR/rdp-pid"
        await_marker 'original-seat held-key repeat' "$RPF_SEAT_TEST_SYNC_DIR/original-held-repeat"
    fi
fi
kill -0 "$client_pid" || fail 'Client exited before seat removal'
if [[ -n $sync_dir ]]; then rm -f -- "$sync_dir/rdp-pid"; fi
stop "$rdp_pid"; rdp_pid=
release_held_key || fail 'Could not release the private X server held key'
removed() { grep -Eq "wl_registry.*[.]global_remove\\($initial\\)" "$evidence/client.log"; }
await "global_remove($initial)" removed
if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_TEST:-0} == 1 ]]; then
    await_marker 'seat-removed callback marker' "$RPF_SEAT_TEST_SYNC_DIR/seat-removed"
    if [[ ${RPF_RUN_WAYLAND_SEAT_REMOVAL_HELD_KEY:-0} == 1 ]]; then
        : > "$RPF_SEAT_TEST_SYNC_DIR/held-key-released"
        await_marker 'old-input drain and quiet interval' "$RPF_SEAT_TEST_SYNC_DIR/old-input-quiet"
    fi
fi
kill -0 "$client_pid" || fail 'Client exited after seat removal'
connect second
if [[ ${RPF_RUN_WAYLAND_SEAT_REMAP_INPUT:-0} == 1 || ${RPF_RUN_WAYLAND_SEAT_REMOVAL_INPUT:-0} == 1 ]]; then
    printf '%s\n' "$rdp_pid" > "$RPF_SEAT_TEST_SYNC_DIR/rdp-pid.tmp"
    mv -- "$RPF_SEAT_TEST_SYNC_DIR/rdp-pid.tmp" "$RPF_SEAT_TEST_SYNC_DIR/rdp-pid"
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
}
export -f rpf_seat_fixture
exec unshare -Urnm bash -c 'rpf_seat_fixture "$@"' bash "$@"
