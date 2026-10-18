#!/usr/bin/env bash
# Root-owned execution only; the source preparer did not execute this script.
set -euo pipefail
dotnet_path=${1:?Pass absolute dotnet path}
host_dll=${2:?Pass absolute root-built CallerHost.dll}
actor_directory=${3:?Pass actor directory}
output_directory=${4:?Pass NEW private output directory}
test ! -e "$output_directory"
mkdir -p "$output_directory"
output_directory=$(cd "$output_directory" && pwd -P)
"$dotnet_path" "$host_dll" --guard-only "$actor_directory" "$output_directory/positive.json" > "$output_directory/positive.log" 2>&1
test -s "$output_directory/positive.json" || { echo 'ERROR: missing positive guard receipt' >&2; exit 1; }
for expected_line in '  "passed": true,' '  "guardOnly": true,' '  "dispatchExecuted": false,'; do
  rg -F -x -q -- "$expected_line" "$output_directory/positive.json" || { echo "ERROR: unexpected positive guard receipt: $expected_line" >&2; exit 1; }
done
run_negative() {
  local label=$1 expected=${2:?Pass exact expected diagnostic}
  if "$dotnet_path" "$host_dll" --guard-only "$output_directory/$label" "$output_directory/$label.json" > "$output_directory/$label.log" 2>&1; then
    echo "ERROR: guard accepted $label" >&2; exit 1
  fi
  if test -e "$output_directory/$label.json"; then
    echo "ERROR: guard wrote a receipt for $label" >&2; exit 1
  fi
  if ! rg -F -x -q -- "Unhandled exception. $expected" "$output_directory/$label.log"; then
    echo "ERROR: unexpected guard failure for $label; inspect $output_directory/$label.log" >&2; exit 1
  fi
}
for name in PresentationFramework PresentationCore WindowsBase RPF.WindowsBase RPF.Core System.Xaml ReactiveUI.Primitives AngleSharp; do
  label="missing-$name"
  cp -a "$actor_directory" "$output_directory/$label"
  rm "$output_directory/$label/$name.dll"
  run_negative "$label" "System.IO.FileNotFoundException: Could not find file '$output_directory/$label/$name.dll'."
done
for label in duplicate-manifest unknown-ninth-manifest missing-manifest-entry corrupt-hash malformed-hash truncated-assembly path-manifest-entry; do
  cp -a "$actor_directory" "$output_directory/$label"
done
for label in duplicate-manifest unknown-ninth-manifest missing-manifest-entry corrupt-hash malformed-hash path-manifest-entry; do
  chmod u+w "$output_directory/$label/CANDIDATE-SHA256SUMS"
done
chmod u+w "$output_directory/truncated-assembly/WindowsBase.dll"
head -n 1 "$actor_directory/CANDIDATE-SHA256SUMS" >> "$output_directory/duplicate-manifest/CANDIDATE-SHA256SUMS"
printf '%064d  Unknown.dll\n' 0 >> "$output_directory/unknown-ninth-manifest/CANDIDATE-SHA256SUMS"
tail -n +2 "$actor_directory/CANDIDATE-SHA256SUMS" > "$output_directory/missing-manifest-entry/CANDIDATE-SHA256SUMS"
sed '1s/^[0-9a-fA-F]/z/' "$actor_directory/CANDIDATE-SHA256SUMS" > "$output_directory/malformed-hash/CANDIDATE-SHA256SUMS"
sed '1s/^[0-9a-fA-F]/0/' "$actor_directory/CANDIDATE-SHA256SUMS" > "$output_directory/corrupt-hash/CANDIDATE-SHA256SUMS"
if cmp -s "$actor_directory/CANDIDATE-SHA256SUMS" "$output_directory/corrupt-hash/CANDIDATE-SHA256SUMS"; then
  sed '1s/^[0-9a-fA-F]/1/' "$actor_directory/CANDIDATE-SHA256SUMS" > "$output_directory/corrupt-hash/CANDIDATE-SHA256SUMS"
fi
sed '1s/  /  fallback\//' "$actor_directory/CANDIDATE-SHA256SUMS" > "$output_directory/path-manifest-entry/CANDIDATE-SHA256SUMS"
truncate -s 1 "$output_directory/truncated-assembly/WindowsBase.dll"
# These six manifest mutations exercise the host's outer root-pin comparison.
# They do not reach or establish coverage of ClosureGuard's inner manifest parser.
for label in duplicate-manifest unknown-ninth-manifest missing-manifest-entry corrupt-hash malformed-hash path-manifest-entry; do
  run_negative "$label" 'System.IO.InvalidDataException: Actor manifest differs from root-sealed new-cohort pins.'
done
run_negative truncated-assembly 'System.IO.InvalidDataException: Candidate changed after sealing: WindowsBase.dll'
echo 'PASS fifteen copied negative controls: eight missing actors, six outer manifest-pin mutations, one truncated actor.'
