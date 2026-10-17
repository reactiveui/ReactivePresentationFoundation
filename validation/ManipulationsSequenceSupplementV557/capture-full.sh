#!/usr/bin/env bash
# ROOT EXECUTOR ONLY. Reuses unchanged frozen availability capture; never rebuilds.
set -euo pipefail
capture_dir=${1:?Pass the existing absolute availability capture directory.}
case "$capture_dir" in /*) ;; *) echo 'Capture directory must be absolute.' >&2; exit 64 ;; esac
if [[ -e "$capture_dir/genuine-full.raw.json" ]]; then echo 'Preserve original full evidence.' >&2; exit 64; fi
if [[ $(cat "$capture_dir/availability.exit.txt") != 0 ]]; then echo 'HOLD: successful genuine availability is required.' >&2; exit 2; fi
if [[ $(cat "$capture_dir/guards.exit.txt") != 0 || $(cat "$capture_dir/capture-original.exit.txt") != 0 ]]; then echo 'HOLD: initial capture and all guards must have passed.' >&2; exit 2; fi
sha256sum -c "$capture_dir/CAPTURE.sha256" > "$capture_dir/full-initial-capture-check.txt"
for name in frozen runtime references source-doc; do sha256sum -c "$capture_dir/$name-before.sha256" > "$capture_dir/full-$name-before-check.txt"; done
host_path="$capture_dir/frozen-host/CallerHost.dll"
caller_path="$capture_dir/frozen-caller/ManipulationsSequenceSupplementCallerV557.dll"
actor_path="$capture_dir/frozen-runtime/System.Windows.Input.Manipulations.dll"
dotnet "$host_path" Inspect "$capture_dir/frozen-runtime" "$caller_path" "$host_path" > "$capture_dir/full-pe-before.raw.json" 2> "$capture_dir/full-pe-before.stderr.txt"
finish() {
    original_exit=$?
    trap - EXIT
    set +e
    guard_exit=0
    for name in frozen runtime references source-doc; do sha256sum -c "$capture_dir/$name-before.sha256" > "$capture_dir/full-$name-after-check.txt" 2>&1 || guard_exit=2; done
    dotnet "$host_path" Inspect "$capture_dir/frozen-runtime" "$caller_path" "$host_path" > "$capture_dir/full-pe-after.raw.json" 2> "$capture_dir/full-pe-after.stderr.txt" || guard_exit=2
    cmp "$capture_dir/full-pe-before.raw.json" "$capture_dir/full-pe-after.raw.json" > "$capture_dir/full-pe-before-after.diff.txt" 2>&1 || guard_exit=2
    printf '%s\n' "$original_exit" > "$capture_dir/full-original.exit.txt"
    printf '%s\n' "$guard_exit" > "$capture_dir/full-guards.exit.txt"
    find "$capture_dir" -type f ! -name FULL-CAPTURE.sha256 -print0 | sort -z | xargs -0 sha256sum > "$capture_dir/FULL-CAPTURE.sha256"
    if [[ "$original_exit" -ne 0 ]]; then exit "$original_exit"; fi
    exit "$guard_exit"
}
trap finish EXIT
# Host repeats its availability gate before calling Run.
set +e
dotnet "$host_path" "$actor_path" "$caller_path" Run genuine > "$capture_dir/genuine-full.raw.json" 2> "$capture_dir/genuine-full.stderr.txt"
full_exit=$?
printf '%s\n' "$full_exit" > "$capture_dir/genuine-full.exit.txt"
set -e
if [[ "$full_exit" -ne 0 ]]; then echo 'HOLD: genuine full capture failed; retain diagnostics.' >&2; exit 2; fi
echo 'Full genuine observations retained. Root must review and pin; no parity verdict is inferred.'
