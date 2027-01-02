#!/bin/bash
# Preparation only. Invoke for X11 or Wayland; never source this file.
set -euo pipefail
umask 077
if [[ ${1-} = --timeout-supervisor ]]; then
    expected_parent=$2
    shift 2
    [[ $PPID = "$expected_parent" ]] || exit 94
    # Keep the timeout's PID as the expected parent for its unshare child.
    exec timeout --foreground -k 5s 150s setpriv --pdeathsig KILL \
        /bin/bash "$0" --namespace-supervisor "$$" "$@"
fi
if [[ ${1-} = --namespace-supervisor ]]; then
    expected_parent=$2
    shift 2
    [[ $PPID = "$expected_parent" ]] || exit 94
    exec unshare --user --map-root-user --mount --pid --fork --mount-proc \
        --propagation private --kill-child=KILL --net \
        /bin/bash "$0" --isolated-worker "$@"
fi
if [[ ${1-} != --isolated-worker ]]; then
    backend=${1:-x11}
    case "$backend" in x11|wayland) ;; *) exit 2 ;; esac
    theme=${2-}
    case "$theme" in ''|breeze_cursors) ;; *) exit 2 ;; esac
    scenario=${3:-multi-order}
    case "$scenario" in multi-order|sequential-acceptance|custom-places|custom-places-bookmarks|escaped-names|encoding-utf8|encoding-latin1|single-dot) ;; *) exit 2 ;; esac
    [[ $# -le 3 ]] || exit 2
    binary=${RPF_QUERY_TEST_BINARY:?absolute test assembly required}
    runner=
    if [[ $backend = wayland ]]; then
        runner=${RPF_WESTON_RUNNER:-/dev/shm/rpf-folder-wayland-runner-20261129/bin/RunUnderWeston.dll}
        [[ $runner = *.dll ]] || exit 2
    fi
    for path in "$binary" ${runner:+"$runner"}; do
        [[ $path = /* && -f $path && -r $path && ! -L $path ]] || exit 2
        [[ $(realpath -e -- "$path") = "$path" ]] || exit 2
    done
    [[ -x /opt/rpf/dotnet/dotnet ]] || exit 2
    available=$(df -B1 --output=avail /mnt/c | tail -1 | tr -d ' ')
    [[ $available =~ ^[0-9]+$ && $available -ge 17179869184 ]] || exit 90
    root=$(mktemp -d /dev/shm/rpf-folder-multi-order-XXXXXX)
    chmod 700 "$root"
    data=$(mktemp -d /dev/shm/rpf-dialog-test-data-XXXXXX)
    state=$(mktemp -d /dev/shm/rpf-dialog-test-state-XXXXXX)
    config=$(mktemp -d /dev/shm/rpf-dialog-test-config-XXXXXX)
    cache=$(mktemp -d /dev/shm/rpf-dialog-test-cache-XXXXXX)
    runtime=$(mktemp -d /dev/shm/rpf-dialog-runtime-XXXXXX)
    echo "receipts=$root"
    script=$(realpath -e -- "$0")
    # A fresh PID namespace contains descendants even if they change sessions.
    # The outer timeout owns unshare; namespace init death kills all descendants.
    parent_pidns=$(readlink /proc/self/ns/pid)
    parent_mntns=$(readlink /proc/self/ns/mnt)
    parent_netns=$(readlink /proc/self/ns/net)
    finish_launcher() {
        code=$?
        trap - EXIT
        mkdir -p -m 700 "$root/receipts"
        shopt -s nullglob
        for artifact in "$data"/gate-* "$data"/*.xbel; do
            if [[ -f $artifact && ! -L $artifact ]]; then
                cp -p -- "$artifact" "$root/receipts/" || code=98
            fi
        done
        printf '%s\n' "$code" > "$root/launcher-exit.txt"
        if [[ $code = 124 || $code = 137 ]]; then
            printf 'outer deadline or forced termination; worker receipts may be incomplete\n' > "$root/timeout.txt"
        fi
        exit "$code"
    }
    trap finish_launcher EXIT
    # On interruption, skip receipt copying while namespace processes may still
    # be active; process death then propagates through the two supervisors.
    trap 'trap - EXIT; exit 130' INT
    trap 'trap - EXIT; exit 143' TERM
    trap 'trap - EXIT; exit 129' HUP
    # No caller environment (including loader/display/bus settings) survives.
    # A failed namespace creation or missing prerequisite never runs the worker.
    set +e
    env -i PATH=/usr/bin:/bin LANG=C.UTF-8 HOME="$root/home" \
        setpriv --pdeathsig TERM /bin/bash "$script" --timeout-supervisor "$$" \
            "$backend" "$binary" "$root" "$parent_pidns" "$parent_mntns" "$parent_netns" \
            "$data" "$state" "$config" "$cache" "$runtime" "$runner" "$theme" "$scenario" &
    supervisor=$!
    wait "$supervisor"
    code=$?
    set -e
    exit "$code"
fi
shift
backend=$1 binary=$2 root=$3
[[ $backend = x11 || $backend = wayland ]] || exit 2
parent_pidns=$4 parent_mntns=$5 parent_netns=$6
data=$7 state=$8 config=$9 cache=${10} runtime=${11} runner=${12}
theme=${13}
case "$theme" in ''|breeze_cursors) ;; *) exit 2 ;; esac
scenario=${14}
case "$scenario" in multi-order|sequential-acceptance|custom-places|custom-places-bookmarks|escaped-names|encoding-utf8|encoding-latin1|single-dot) ;; *) exit 2 ;; esac
# Refuse direct worker invocation outside the required isolation boundary.
[[ $$ = 1 && $(readlink /proc/self/ns/pid) != "$parent_pidns" &&
   $(readlink /proc/self/ns/mnt) != "$parent_mntns" &&
   $(readlink /proc/self/ns/net) != "$parent_netns" ]] || exit 94
[[ $(findmnt --first-only -n -o FSTYPE --target /proc) = proc ]] || exit 94
[[ -z $(findmnt -rn -o PROPAGATION | rg 'shared|slave') ]] || exit 94
# X11 TCP is reachable only inside this private network namespace.
ip link set lo up || exit 94
[[ $(cat /sys/class/net/lo/operstate) = unknown || $(cat /sys/class/net/lo/operstate) = up ]] || exit 94
printf 'pid=%s\npidns=%s\nmountns=%s\nnetns=%s\n' "$$" \
    "$(readlink /proc/self/ns/pid)" "$(readlink /proc/self/ns/mnt)" \
    "$(readlink /proc/self/ns/net)" > "$root/isolation.txt"
mkdir -m 700 "$HOME"
export DOTNET_ROOT=/opt/rpf/dotnet DOTNET_HOST_PATH=/opt/rpf/dotnet/dotnet DOTNET_PROCESSOR_COUNT=4
export DOTNET_CLI_TELEMETRY_OPTOUT=1 TESTINGPLATFORM_TELEMETRY_OPTOUT=1 GSETTINGS_BACKEND=memory
export RPF_FILE_DIALOG_NATIVE_TESTS=1
case "$scenario" in
    sequential-acceptance)
        export RPF_FOLDER_SEQUENTIAL_ACCEPTANCE_TESTS=1
        test_name=SequentialFolderAcceptanceUsesEachCallerThread ;;
    multi-order)
        export RPF_FOLDER_MULTI_ORDER_RETRY_TESTS=1
        test_name=NativeFolderMultiSelectionOrderSurvivesVetoRetry ;;
    custom-places)
        export RPF_CUSTOM_PLACES_FOCUSED_TESTS=1
        test_name=NativeOpenAndSaveOperateCorrectly ;;
    custom-places-bookmarks)
        export RPF_CUSTOM_PLACES_FOCUSED_TESTS=1
        export RPF_TEST_BOOKMARK_FIRST="$root/bookmark-first" RPF_TEST_BOOKMARK_SECOND="$root/bookmark-second"
        mkdir -m 700 "$RPF_TEST_BOOKMARK_FIRST" "$RPF_TEST_BOOKMARK_SECOND" "$config/gtk-3.0"
        printf 'file://%s First fixture bookmark\nfile://%s Second fixture bookmark\n' \
            "$RPF_TEST_BOOKMARK_FIRST" "$RPF_TEST_BOOKMARK_SECOND" > "$config/gtk-3.0/bookmarks"
        test_name=NativeOpenAndSaveOperateCorrectly ;;
    escaped-names)
        export RPF_FOLDER_ESCAPED_NAMES_FOCUSED_TESTS=1
        test_name=NativeOpenAndSaveOperateCorrectly ;;
    single-dot)
        export RPF_FOLDER_SINGLE_DOT_TESTS=1
        test_name=NativeOpenAndSaveOperateCorrectly ;;
    encoding-utf8|encoding-latin1)
        export RPF_FOLDER_ENCODING_FOCUSED_TESTS=1
        if [[ $scenario = encoding-utf8 ]]; then
            export G_FILENAME_ENCODING=UTF-8
        else
            export G_FILENAME_ENCODING=ISO-8859-1
        fi
        test_name=NativeOpenAndSaveOperateCorrectly ;;
esac
export XDG_RUNTIME_DIR="$runtime" XDG_DATA_HOME="$data" XDG_STATE_HOME="$state" XDG_CONFIG_HOME="$config" XDG_CACHE_HOME="$cache"
export TMPDIR=/dev/shm
if [[ -n $theme ]]; then export XCURSOR_THEME="$theme"; fi
for dir in "$HOME" "$XDG_RUNTIME_DIR" "$XDG_DATA_HOME" "$XDG_STATE_HOME" "$XDG_CONFIG_HOME" "$XDG_CACHE_HOME"; do
    [[ -d $dir && ! -L $dir && $(stat -c %u "$dir") = $(id -u) && $(stat -c %a "$dir") = 700 ]] || exit 94
done
printf 'backend=%s\nhome=%s\ndata=%s\nstate=%s\nconfig=%s\ncache=%s\nruntime=%s\nbinary=%s\n' "$backend" "$HOME" "$XDG_DATA_HOME" "$XDG_STATE_HOME" "$XDG_CONFIG_HOME" "$XDG_CACHE_HOME" "$XDG_RUNTIME_DIR" "$binary" > "$root/environment.txt"
printf 'cursor_theme=%s\n' "${theme:-default}" >> "$root/environment.txt"
printf 'scenario=%s\n' "$scenario" >> "$root/environment.txt"
printf 'filename_encoding=%s\n' "${G_FILENAME_ENCODING:-default}" >> "$root/environment.txt"
input_paths() {
    find "$(dirname "$binary")" -maxdepth 1 -type f \( -name '*.dll' -o -name '*.so' -o -name '*.json' \) -print0
    if [[ $backend = wayland ]]; then
        find "$(dirname "$runner")" -maxdepth 1 -type f \( -name '*.dll' -o -name '*.so' -o -name '*.json' \) -print0
    fi
}
input_paths | sort -zu > "$root/input-paths.bin"
xargs -0 sha256sum < "$root/input-paths.bin" > "$root/input-sha256.txt"
sha256sum -- "$binary" >> "$root/input-sha256.txt"
if [[ $backend = x11 || $backend = wayland ]]; then
    export GDK_BACKEND=x11 XAUTHORITY="$root/Xauthority"
    : > "$XAUTHORITY"
    cookie=$(od -An -N16 -tx1 /dev/urandom | tr -d ' \n')
    [[ ${#cookie} = 32 ]] || exit 2
    printf 'add :0 MIT-MAGIC-COOKIE-1 %s\n' "$cookie" | xauth -f "$XAUTHORITY" source -
    Xvfb -auth "$XAUTHORITY" -displayfd 3 -screen 0 1280x900x24 -nolisten unix -nolisten local -listen tcp 3> "$root/display.txt" > "$root/display.log" 2>&1 &
    server=$!
    for ((n=0;n<100;n++)); do
        kill -0 "$server" || exit 95
        [[ -s $root/display.txt ]] && break
        sleep .1
    done
    display=$(cat "$root/display.txt")
    [[ $display =~ ^[0-9]+$ ]] || exit 95
    export DISPLAY="localhost:$display"
    printf 'add %s MIT-MAGIC-COOKIE-1 %s\n' "$DISPLAY" "$cookie" | xauth -f "$XAUTHORITY" source -
    timeout -k 2s 5s xdpyinfo > "$root/display-info.txt"
    set +e
    timeout -k 2s 5s env XAUTHORITY=/dev/null xdpyinfo > "$root/unauthorized-display-info.txt" 2>&1
    auth_status=$?
    set -e
    [[ $auth_status != 0 ]] || exit 92
    [[ $auth_status != 124 && $auth_status != 137 ]] || exit 96
    rg -qi 'authorization required|no protocol specified|invalid MIT-MAGIC-COOKIE-1 key' "$root/unauthorized-display-info.txt" || exit 93
    timeout -k 2s 5s xdpyinfo > "$root/display-info-after-auth-check.txt"
fi
available=$(df -B1 --output=avail /mnt/c | tail -1 | tr -d ' ')
[[ $available =~ ^[0-9]+$ && $available -ge 17179869184 ]] || exit 90
mkdir -m 700 "$root/receipts"
set +e
# The outer PID namespace bounds all test and helper descendants.
# D-Bus and display helpers share only this private namespace.
coverage_args=()
if [[ $scenario = encoding-utf8 ]]; then
    coverage_args=(--coverage --coverage-output-format cobertura --coverage-output "$root/results/encoding.cobertura.xml")
fi
if [[ $backend = wayland ]]; then
    export RPF_WESTON_NESTED_X11=1 GDK_BACKEND=wayland
    printf 'runner=%s\n' "$runner" >> "$root/environment.txt"
    coproc WESTON { /opt/rpf/dotnet/dotnet "$runner" --serve; }
    weston_pid=$WESTON_PID
    weston_in=${WESTON[1]}
    weston_out=${WESTON[0]}
    for field in XDG_RUNTIME_DIR WAYLAND_DISPLAY DISPLAY XAUTHORITY RPF_NESTED_WESTON_PID RPF_NESTED_XVFB_PID; do
        IFS= read -r -d '' -u "$weston_out" "$field" || exit 1
        [[ -n ${!field} ]] || exit 1
        export "$field"
    done
fi
timeout --foreground -k 5s 90s dbus-run-session -- \
    /opt/rpf/dotnet/dotnet "$binary" \
    --treenode-filter "/*/*/FileDialogNativeTests/$test_name" \
    --minimum-expected-tests 1 --zero-tests-policy strict --no-ansi --progress off \
    "${coverage_args[@]}" \
    --results-directory "$root/results" > "$root/tests.log" 2>&1
code=$?
if [[ $backend = wayland ]]; then
    exec {weston_in}>&-
    wait "$weston_pid" || code=1
fi
set -e
if ! sha256sum -c "$root/input-sha256.txt" > "$root/input-check.txt"; then code=98; fi
input_paths | sort -zu > "$root/input-paths-after.bin"
if ! cmp "$root/input-paths.bin" "$root/input-paths-after.bin"; then code=98; fi
# Preserve any recent-history receipts without changing the test data.
shopt -s nullglob
for artifact in "$XDG_DATA_HOME"/gate-* "$XDG_DATA_HOME"/*.xbel; do
    [[ -f $artifact && ! -L $artifact ]] && cp -p -- "$artifact" "$root/receipts/"
done
if [[ $code = 0 ]]; then
    rg -q '^[[:space:]]*skipped: 0[[:space:]]*$' "$root/tests.log" || code=91
fi
printf '%s\n' "$code" > "$root/exit.txt"
echo "$backend $scenario exit=$code"
exit "$code"
