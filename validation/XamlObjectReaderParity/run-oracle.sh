#!/usr/bin/env bash
set -eu
cd "$(dirname "$0")/../.."
base=validation/XamlObjectReaderParity
runtime="$base/records/genuine-stage"
mkdir -p "$runtime" "$base/records/cases"
cp "$base/Oracle/bin/Release/net10.0/"* "$runtime/"
cp artifacts/reference-extension-oracle/System.Xaml.dll artifacts/reference-extension-oracle/WindowsBase.dll "$runtime/"
cmp artifacts/reference-extension-oracle/System.Xaml.dll "$runtime/System.Xaml.dll"
cmp artifacts/reference-extension-oracle/WindowsBase.dll "$runtime/WindowsBase.dll"
caller="$runtime/XamlObjectReaderParity.CanonicalCaller.dll"
COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 /workspace/toolchains/dotnet/dotnet "$caller" --list > "$base/records/case-list.txt"
: > "$base/records/process-exits.tsv"
while IFS= read -r name; do
 set +e
 COMPlus_ReadyToRun=0 DOTNET_PROCESSOR_COUNT=2 timeout --kill-after=2s 20s /workspace/toolchains/dotnet/dotnet "$caller" "$name" > "$base/records/cases/$name.json" 2> "$base/records/cases/$name.stderr"
 status=$?
 set -e
 printf '%s\t%s\n' "$name" "$status" >> "$base/records/process-exits.tsv"
done < "$base/records/case-list.txt"
