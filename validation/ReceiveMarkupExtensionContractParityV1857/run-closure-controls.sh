#!/usr/bin/env bash
set -euo pipefail
dotnet_path=${1:?Pass absolute dotnet path}
host_directory=${2:?Pass root-built CallerHost output directory with sealed actual closure}
output_directory=${3:?Pass a NEW private controls output directory}
test ! -e "$output_directory"
mkdir -p "$output_directory"
host_dll=CallerHost.dll
"$dotnet_path" "$host_directory/$host_dll" --guard-only > "$output_directory/positive.log" 2>&1
run_negative() {
  local label=$1
  if "$dotnet_path" "$output_directory/$label/$host_dll" --guard-only > "$output_directory/$label.log" 2>&1; then
    echo "ERROR: guard accepted $label" >&2
    exit 1
  fi
}
for name in PresentationFramework PresentationCore WindowsBase RPF.WindowsBase RPF.Core System.Xaml ReactiveUI.Primitives AngleSharp; do
  label="missing-$name"
  cp -a "$host_directory" "$output_directory/$label"
  rm "$output_directory/$label/$name.dll"
  run_negative "$label"
done
for label in duplicate-manifest unknown-ninth-manifest missing-manifest-entry corrupt-hash malformed-hash truncated-assembly path-manifest-entry; do
  cp -a "$host_directory" "$output_directory/$label"
done
head -n 1 "$host_directory/CANDIDATE-SHA256SUMS" >> "$output_directory/duplicate-manifest/CANDIDATE-SHA256SUMS"
printf '%064d  Unknown.dll\n' 0 >> "$output_directory/unknown-ninth-manifest/CANDIDATE-SHA256SUMS"
tail -n +2 "$host_directory/CANDIDATE-SHA256SUMS" > "$output_directory/missing-manifest-entry/CANDIDATE-SHA256SUMS"
sed '1s/^[0-9a-fA-F]/z/' "$host_directory/CANDIDATE-SHA256SUMS" > "$output_directory/malformed-hash/CANDIDATE-SHA256SUMS"
sed '1s/^[0-9a-fA-F]/0/' "$host_directory/CANDIDATE-SHA256SUMS" > "$output_directory/corrupt-hash/CANDIDATE-SHA256SUMS"
if cmp -s "$host_directory/CANDIDATE-SHA256SUMS" "$output_directory/corrupt-hash/CANDIDATE-SHA256SUMS"; then
  sed '1s/^[0-9a-fA-F]/1/' "$host_directory/CANDIDATE-SHA256SUMS" > "$output_directory/corrupt-hash/CANDIDATE-SHA256SUMS"
fi
sed '1s/  /  fallback\//' "$host_directory/CANDIDATE-SHA256SUMS" > "$output_directory/path-manifest-entry/CANDIDATE-SHA256SUMS"
truncate -s 1 "$output_directory/truncated-assembly/WindowsBase.dll"
for label in duplicate-manifest unknown-ninth-manifest missing-manifest-entry corrupt-hash malformed-hash truncated-assembly path-manifest-entry; do
  run_negative "$label"
done
echo 'PASS fifteen negative controls in separate private copies; all eight physical assemblies required.'
