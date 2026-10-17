#!/usr/bin/env bash
# Prepared only: the root coordinator runs this after final source, actual feed,
# paired actors, apphost and immutable inputs have been produced.
set -euo pipefail
[[ $# == 3 ]] || { echo 'Usage: run-collection.sh INPUTS_JSON FOCUSED_APPHOST RESULTS_DIRECTORY' >&2; exit 2; }
inputs=$(/usr/bin/realpath "$1")
apphost=$(/usr/bin/realpath "$2")
results=$(/usr/bin/realpath -m "$3")
[[ $(basename "$apphost") == Focused && -x "$apphost" && ! -e $(dirname "$apphost")/dotnet ]] || { echo 'Direct Focused apphost required; no adjacent dotnet launcher.' >&2; exit 2; }
[[ ! -e "$results" ]] || { echo 'Fresh results directory required.' >&2; exit 2; }
mkdir -p "$results"
export RPF_V388_INPUTS="$inputs"
printf 'watchdog_seconds=180\nkill_grace_seconds=5\nfixed_process_path=%s\n' "$apphost" > "$results/launch.txt"
/usr/bin/sha256sum "$inputs" "$apphost" "$(dirname "$apphost")/Focused.dll" "$(dirname "$apphost")/Focused.pdb" >> "$results/launch.txt"
/usr/bin/cat /proc/sys/kernel/random/boot_id > "$results/kernel-boot-id.txt"
printf '%q ' /usr/bin/timeout --signal=TERM --kill-after=5s 180s "$apphost" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$results" >> "$results/launch.txt"
printf '\n' >> "$results/launch.txt"
# The watchdog is the outer process for the apphost and all child verifiers.
/usr/bin/timeout --signal=TERM --kill-after=5s 180s "$apphost" --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory "$results" > "$results/collection.log" 2>&1 &
watchdog=$!
printf 'watchdog_pid=%s\n' "$watchdog" >> "$results/launch.txt"
monitor() {
    while kill -0 "$watchdog" 2>/dev/null; do
        printf 'snapshot_utc=%s\n' "$(/usr/bin/date -u +%FT%T.%NZ)"
        # Kernel snapshots include PID/PPID, executable links and command lines.
        # Select descendants after reading all PPIDs to preserve parentage.
        declare -A parents=() selected=()
        selected[$watchdog]=1
        for status in /proc/[0-9]*/status; do
            pid=${status#/proc/}; pid=${pid%/status}
            [[ -r "$status" ]] || continue
            while read -r key value _; do
                [[ $key != PPid: ]] || { parents[$pid]=$value; break; }
            done < "$status" 2>/dev/null || true
        done
        for ((pass=0; pass<8; pass++)); do
            for pid in "${!parents[@]}"; do
                [[ -z ${selected[${parents[$pid]}]:-} ]] || selected[$pid]=1
            done
        done
        for pid in "${!selected[@]}"; do
            [[ -r /proc/$pid/cmdline ]] || continue
            printf 'pid=%s ppid=%s exe=%s cmd=' "$pid" "${parents[$pid]:-unknown}" "$(/usr/bin/readlink -f "/proc/$pid/exe" 2>/dev/null || true)"
            /usr/bin/tr '\0' ' ' < "/proc/$pid/cmdline" 2>/dev/null || true
            printf '\n'
        done
        unset parents selected
        /usr/bin/sleep 0.25
    done
}
monitor > "$results/kernel-process-lineage.txt" &
monitor_pid=$!
set +e
wait "$watchdog"
code=$?
wait "$monitor_pid"
set -e
printf 'collector_exit=%s\n' "$code" >> "$results/launch.txt"
/usr/bin/sha256sum "$inputs" "$apphost" "$(dirname "$apphost")/Focused.dll" "$(dirname "$apphost")/Focused.pdb" >> "$results/launch.txt"
exit "$code"
