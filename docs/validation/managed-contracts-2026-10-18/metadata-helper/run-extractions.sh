#!/usr/bin/env bash
# Root-only execution after review/build. This preparation agent did not run it.
set -euo pipefail
proposal=/workspace/scratch/direct-main-metadata-profile-v3164
tool=${1:?Supply the root-built DirectMainMetadataProfile.dll absolute path}
output=${2:?Supply a fresh absolute output directory}
dotnet_command=${DOTNET_COMMAND:-dotnet}
case "$tool:$output" in /*:/*) ;; *) exit 2 ;; esac
test ! -e "$output"
mkdir -p "$output"
candidate=/tmp/family-main-artifacts-v2772/bin/RPF.Presentation.Tests/release_net10.0
reference=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0
runtime=/tmp/genuine-wpf-runtime-v2169
while IFS=$'\t' read -r name assembly type; do
    "$dotnet_command" "$tool" extract-profile actual-main-v3164 "$proposal/manifests/actual-main.tsv" 0a3634004ce637d884ba1cba1e9ee929b19e91c4b176e99b934819c80e098d0a "$candidate/$assembly.dll" "$type" > "$output/$name.candidate.raw.json"
    "$dotnet_command" "$tool" extract-profile genuine-reference-v3164 "$proposal/manifests/genuine-reference.tsv" 74a8b86dea27e199b0a5b8785c82eb269821cba5c5efb25bf560b3e87bc3cae3 "$reference/$assembly.dll" "$type" > "$output/$name.reference.raw.json"
    "$dotnet_command" "$tool" extract-profile genuine-runtime4-v3164 "$proposal/manifests/genuine-runtime4.tsv" 41b6d098d21813d4e717e49d7f832264e6b176ae72b1b684f46b122b13290bea "$runtime/$assembly.dll" "$type" > "$output/$name.runtime.raw.json"
    for oracle in reference runtime; do
        if "$dotnet_command" "$tool" compare "$output/$name.$oracle.raw.json" "$output/$name.candidate.raw.json" > "$output/$name.$oracle.compare.json"; then
            result=0
        else
            result=$?
        fi
        printf '%s\t%s\t%s\n' "$name" "$oracle" "$result" >> "$output/comparison-exits.tsv"
    done
done < "$proposal/types.tsv"
