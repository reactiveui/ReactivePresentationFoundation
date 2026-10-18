#!/usr/bin/env bash
set -euo pipefail
dotnet_path=${1:?Pass absolute dotnet path}
host_dll=${2:?Pass absolute root-built CallerHost.dll}
actor_directory=${3:?Pass actor directory}
output_directory=${4:?Pass NEW private output directory}
test ! -e "$output_directory"
mkdir -p "$output_directory"
"$dotnet_path" "$host_dll" --guard-only "$actor_directory" "$output_directory/positive.json" > "$output_directory/positive.log" 2>&1
run_negative() {
  local label=$1
  if "$dotnet_path" "$host_dll" --guard-only "$output_directory/$label" "$output_directory/$label.json" > "$output_directory/$label.log" 2>&1; then
    echo "ERROR: guard accepted $label" >&2; exit 1
  fi
}
for name in PresentationFramework PresentationCore WindowsBase RPF.WindowsBase RPF.Core System.Xaml ReactiveUI.Primitives AngleSharp; do
  label="missing-$name"
  cp -a "$actor_directory" "$output_directory/$label"
  rm "$output_directory/$label/$name.dll"
  run_negative "$label"
done
for label in duplicate-manifest unknown-ninth-manifest missing-manifest-entry corrupt-hash malformed-hash truncated-assembly path-manifest-entry; do
  cp -a "$actor_directory" "$output_directory/$label"
done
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
for label in duplicate-manifest unknown-ninth-manifest missing-manifest-entry corrupt-hash malformed-hash truncated-assembly path-manifest-entry; do run_negative "$label"; done
echo 'PASS fifteen copied negative controls, eight actual physical actors required.'
