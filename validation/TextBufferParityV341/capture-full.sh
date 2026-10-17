#!/usr/bin/env bash
# Root-only execution instructions; preparation does not run this script.
set -euo pipefail
capture_dir=${1:?Pass the existing absolute availability capture directory.}
case "$capture_dir" in /*) ;; *) echo 'Capture directory must be absolute.' >&2; exit 64 ;; esac
cohort_dir=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
repo_dir=$(cd -- "$cohort_dir/../.." && pwd)
cd -- "$repo_dir"
runtime_dir="$repo_dir/artifacts/resource-reference-exception/oracle"
host_path="$capture_dir/frozen-host/CallerHost.dll"
caller_path="$capture_dir/frozen-caller/TextBufferReferenceCaller.dll"
if [[ -e "$capture_dir/genuine-full.raw.json" ]]; then
    echo 'Full capture already exists; preserve original evidence.' >&2
    exit 64
fi
sha256sum -c "$capture_dir/frozen-before.sha256" > "$capture_dir/full-frozen-before-check.txt"
sha256sum -c "$capture_dir/runtime-before.sha256" > "$capture_dir/full-runtime-before-check.txt"
sha256sum -c "$capture_dir/references-before.sha256" > "$capture_dir/full-references-before-check.txt"
sha256sum -c "$capture_dir/source-doc-before.sha256" > "$capture_dir/full-source-before-check.txt"
set +e
dotnet "$host_path" "$runtime_dir/PresentationCore.dll" "$caller_path" Run genuine > "$capture_dir/genuine-full.raw.json" 2> "$capture_dir/genuine-full.stderr.txt"
full_exit=$?
printf '%s\n' "$full_exit" > "$capture_dir/genuine-full.exit.txt"
set -e
sha256sum -c "$capture_dir/frozen-before.sha256" > "$capture_dir/full-frozen-after-check.txt"
sha256sum -c "$capture_dir/runtime-before.sha256" > "$capture_dir/full-runtime-after-check.txt"
sha256sum -c "$capture_dir/references-before.sha256" > "$capture_dir/full-references-after-check.txt"
sha256sum -c "$capture_dir/source-doc-before.sha256" > "$capture_dir/full-source-after-check.txt"
dotnet "$host_path" Inspect "$runtime_dir" "$caller_path" "$host_path" > "$capture_dir/full-pe-after.raw.json" 2> "$capture_dir/full-pe-after.stderr.txt"
if [[ "$full_exit" -ne 0 ]]; then
    echo 'HOLD: genuine full matrix failed; preserve and inspect original nested diagnostics.' >&2
    exit 2
fi
echo 'Full attempt retained. Root must review availability, bindings and all observations; no parity acceptance is inferred.'
