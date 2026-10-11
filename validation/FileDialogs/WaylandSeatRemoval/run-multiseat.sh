#!/usr/bin/env bash
# Isolated Weston wire driver for the opt-in GTK multiseat TUnit observer.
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
RPF_MULTISEAT_PARENT_NETNS=$(readlink /proc/self/ns/net)
RPF_MULTISEAT_PARENT_MNTNS=$(readlink /proc/self/ns/mnt)
export RPF_MULTISEAT_PARENT_NETNS RPF_MULTISEAT_PARENT_MNTNS

# Export the fixture body to the new namespace instead of exposing a script
# child-entry switch that could skip unshare or private mount setup.
rpf_multiseat_fixture() {
set -Eeuo pipefail
umask 077
current_netns=$(readlink /proc/self/ns/net)
current_mntns=$(readlink /proc/self/ns/mnt)
[[ -n ${RPF_MULTISEAT_PARENT_NETNS:-} && $current_netns != "$RPF_MULTISEAT_PARENT_NETNS" &&
   -n ${RPF_MULTISEAT_PARENT_MNTNS:-} && $current_mntns != "$RPF_MULTISEAT_PARENT_MNTNS" ]] || {
    echo 'Private network and mount namespaces were not established; refusing X connections or input.' >&2; exit 2;
}
# Abstract X sockets are isolated by the network namespace. A private /tmp
# also replaces WSLg's protected X socket symlink with a real private directory.
ip link set lo up
[[ -d /tmp && ! -L /tmp ]] || { echo 'A real /tmp mount point is required; refusing X connections or input.' >&2; exit 2; }
mount -t tmpfs -o mode=1777 tmpfs /tmp
mkdir -m 1777 /tmp/.X11-unix
if [[ ${1:-} == -- ]]; then shift; fi
if (($# == 0)); then echo 'Pass the focused TUnit client command after --.' >&2; exit 2; fi
for executable in weston Xvfb xfreerdp xauth openssl awk timeout xdpyinfo setsid ps tr; do
    command -v "$executable" >/dev/null || { echo "Missing: $executable" >&2; exit 2; }
done
if [[ ${RPF_MULTISEAT_INPUT:-0} == 1 ]]; then
    command -v xdotool >/dev/null || { echo 'Missing: xdotool' >&2; exit 2; }
fi
evidence=${RPF_MULTISEAT_EVIDENCE:-$(mktemp -d /var/tmp/rpf-multiseat-evidence.XXXXXXXX)}
mkdir -p "$evidence"
evidence=$(realpath "$evidence")
[[ $evidence != /tmp && $evidence != /tmp/* ]] || { echo 'Retained evidence must be outside the disposable /tmp namespace.' >&2; exit 2; }
printf 'parent_netns=%s\nprivate_netns=%s\nparent_mntns=%s\nprivate_mntns=%s\n' \
    "$RPF_MULTISEAT_PARENT_NETNS" "$current_netns" "$RPF_MULTISEAT_PARENT_MNTNS" "$current_mntns" >"$evidence/isolation.log"
runtime=$(mktemp -d /tmp/rpf-multiseat-runtime.XXXXXXXX)
sync=$(mktemp -d /tmp/rpf-multiseat-sync.XXXXXXXX)
weston_pid= xvfb_pid= client_pid= first_pid= second_pid= third_pid=
group_exists() { ps -eo sid=,pgid=,stat= 2>/dev/null | awk -v id="$1" '$1 == id && $2 == id && $3 !~ /^Z/ { found=1 } END { exit !found }'; }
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
    local status=$?
    trap - EXIT
    stop "$third_pid"; stop "$second_pid"; stop "$first_pid"; stop "$client_pid"; stop "$weston_pid"; stop "$xvfb_pid"
    cp -a "$sync" "$evidence/markers"
    rm -rf -- "$runtime" "$sync"
    echo "Evidence: $evidence (exit $status)"
    exit "$status"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
fail() { echo "$*" | tee -a "$evidence/result.txt" >&2; exit 1; }
await() {
    local description=$1; shift
    for ((i=0; i<250; i++)); do
        "$@" && return 0
        [[ -z $weston_pid ]] || kill -0 "$weston_pid" 2>/dev/null || fail 'Weston exited'
        [[ -z $client_pid ]] || kill -0 "$client_pid" 2>/dev/null || fail "Client exited before $description"
        sleep .1
    done
    fail "Timed out: $description"
}
export XDG_RUNTIME_DIR=$runtime WAYLAND_DISPLAY=rpf-multiseat XAUTHORITY=$runtime/Xauthority
port=${RPF_MULTISEAT_PORT:-33992}
[[ $port =~ ^[0-9]+$ ]] && ((port > 1024 && port < 65536)) || fail 'Invalid RDP port.'
display=$((200 + RANDOM % 30000)); export DISPLAY=:$display
touch "$XAUTHORITY"
cookie=$(openssl rand -hex 16)
xauth -f "$XAUTHORITY" add "$DISPLAY" MIT-MAGIC-COOKIE-1 "$cookie"
xauth -f "$XAUTHORITY" nlist | sed 's/^..../ffff/' >"$runtime/cookie"
xauth -f "$XAUTHORITY" nmerge "$runtime/cookie"
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj /CN=localhost -keyout "$runtime/key.pem" -out "$runtime/cert.pem" >"$evidence/tls.log" 2>&1
setsid Xvfb "$DISPLAY" -nopn -screen 0 1280x800x24 -nolisten tcp -auth "$XAUTHORITY" >"$evidence/xvfb.log" 2>&1 & xvfb_pid=$!
x_ready() { kill -0 "$xvfb_pid" 2>/dev/null && timeout 1 xdpyinfo >/dev/null 2>&1; }
await 'authenticated private X display' x_ready
setsid weston --backend=rdp --renderer=pixman --shell=kiosk-shell.so --no-config --socket="$WAYLAND_DISPLAY" --address=127.0.0.1 --port="$port" --rdp-tls-key="$runtime/key.pem" --rdp-tls-cert="$runtime/cert.pem" >"$evidence/weston.log" 2>&1 & weston_pid=$!
await 'Wayland socket' test -S "$runtime/$WAYLAND_DISPLAY"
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
    env "${private_env[@]}" setsid xfreerdp /v:127.0.0.1:"$port" /t:"rpf-multiseat-$1" /u:rpf-seat /d:WORKGROUP /p:fixture /cert:ignore /sec:tls /size:1024x768 /log-level:WARN >"$evidence/rdp-$1.log" 2>&1 &
    CONNECTED_PID=$!
    case $1 in first) first_pid=$CONNECTED_PID;; second) second_pid=$CONNECTED_PID;; third) third_pid=$CONNECTED_PID;; esac
    await 'private FreeRDP environment' rdp_environment_matches "$CONNECTED_PID" "$executable" "$evidence/rdp-$1-environment.log" "${private_env[@]}"
}
connect first; first_pid=$CONNECTED_PID
rdp_ready() { grep -q convert_rdp_keyboard_to_xkb_rule_names "$evidence/weston.log"; }
await 'initial RDP seat' rdp_ready
mkdir -p "$runtime/data" "$runtime/state" "$runtime/config" "$runtime/cache"
client_env=("RPF_RUN_WAYLAND_MULTISEAT_TEST=1" "RPF_MULTISEAT_SYNC=$sync" "WAYLAND_DEBUG=1" "GDK_BACKEND=wayland" "GSETTINGS_BACKEND=memory" "XDG_DATA_HOME=$runtime/data" "XDG_STATE_HOME=$runtime/state" "XDG_CONFIG_HOME=$runtime/config" "XDG_CACHE_HOME=$runtime/cache")
if [[ ${RPF_MULTISEAT_FATAL_CRITICALS:-0} == 1 ]]; then client_env+=("G_DEBUG=fatal-criticals"); fi
if [[ ${RPF_MULTISEAT_TRACE_LOADER:-0} == 1 ]]; then client_env+=("LD_DEBUG=libs"); fi
if [[ -n ${RPF_MULTISEAT_GTK_LIBDIR:-} ]]; then
    [[ -d $RPF_MULTISEAT_GTK_LIBDIR ]] || fail 'GTK library directory does not exist.'
    client_env+=("LD_LIBRARY_PATH=$RPF_MULTISEAT_GTK_LIBDIR${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}")
fi
env "${client_env[@]}" setsid "$@" >"$evidence/client.log" 2>&1 & client_pid=$!
await 'GTK observer ready' test -f "$sync/observer-ready"
seat_id() { awk -v wanted="$1" '/wl_registry.*[.]global\(/ && /"wl_seat"/ { s=$0; sub(/.*global\(/,"",s); sub(/,.*/,"",s); if (++n == wanted) { print s; exit } }' "$evidence/client.log"; }
verify_bind() {
    local global=$1 proxy
    proxy=$(cat "$sync/$2")
    [[ $global =~ ^[0-9]+$ && $proxy =~ ^[0-9]+$ ]] || fail 'Invalid seat or proxy ID.'
    grep -F "bind($global, \"wl_seat\"," "$evidence/client.log" | grep -Eq "new id [^#]*#$proxy\\)" || fail "GTK proxy $proxy was not bound to global $global."
}
initial=$(seat_id 1)
[[ -n $initial ]] || fail 'Initial seat was not observed on the wire.'
verify_bind "$initial" initial-proxy
marker_true() { [[ -f $1 ]] && grep -qx 'True' "$1"; }
survivor_input() {
    [[ ${RPF_MULTISEAT_INPUT:-0} == 1 ]] || return 0
    local phase=$1 window owner
    await "$phase input observer" test -f "$sync/input-$phase-ready"
    # The display is the authenticated Xvfb created above. Only focus a window
    # owned by the original client process; no ambient desktop is accessed.
    kill -0 "$first_pid" || fail 'Original RDP client exited before input.'
    window=$(timeout 2 xdotool search --onlyvisible --name '^rpf-multiseat-first$') || fail 'Original private RDP window missing.'
    [[ $window =~ ^[0-9]+$ ]] || fail 'Original RDP window is not unique.'
    owner=$(timeout 2 xdotool getwindowpid "$window") || fail 'Original RDP window PID unavailable.'
    [[ $owner == "$first_pid" ]] || fail 'Original RDP window belongs to another process.'
    timeout 2 xdotool windowraise "$window" windowfocus --sync "$window" mousemove --window "$window" 320 240 click 1 || fail 'Could not focus original private RDP client.'
    sleep .2
    timeout 2 xdotool key --clearmodifiers F8 || fail 'Could not submit original-seat F8.'
    await "$phase original-seat GTK press and release" marker_true "$sync/input-$phase-observed"
}
survivor_input initial
connect second; second_pid=$CONNECTED_PID
await 'second GTK seat callback and both seats' marker_true "$sync/both-seats"
survivor_input both
second=$(seat_id 2)
[[ -n $second && $second != "$initial" ]] || fail 'Second distinct seat global missing.'
verify_bind "$second" second-proxy
kill -0 "$first_pid" && kill -0 "$second_pid" || fail 'An RDP client exited early.'
stop "$second_pid"; second_pid=
await 'second GTK seat removal and original survival' marker_true "$sync/second-removed"
survivor_input removed
grep -Eq "wl_registry.*global_remove\\($second\\)" "$evidence/client.log" || fail 'Second seat removal missing on the wire.'
connect third; third_pid=$CONNECTED_PID
await 'replacement GTK seat callback and original survival' marker_true "$sync/replacement-observed"
survivor_input replacement
third=$(seat_id 3)
[[ -n $third && $third != "$initial" && $third != "$second" ]] || fail 'Third distinct seat global missing.'
verify_bind "$third" replacement-proxy
! grep -Eq "wl_registry.*global_remove\\($initial\\)" "$evidence/client.log" || fail 'The original seat was removed.'
kill -0 "$first_pid" && kill -0 "$third_pid" || fail 'An RDP client exited early.'
if ! wait "$client_pid"; then client_pid=; fail 'TUnit observer failed.'; fi
client_pid=
printf 'PASS: seat %s survived removal of %s and addition of %s.\n' "$initial" "$second" "$third" | tee "$evidence/result.txt"
}
export -f rpf_multiseat_fixture
exec unshare -Urnm bash -c 'rpf_multiseat_fixture "$@"' bash "$@"
