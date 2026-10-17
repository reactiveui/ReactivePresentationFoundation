#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
source /workspace/setup/activate.sh
export DOTNET_PROCESSOR_COUNT=2
task_root=$PWD/validation/KeyTimeParity
record_root=${1:-$task_root/records/rerun}
mkdir -p "$record_root" "$task_root/runtime" "$task_root/Caller/bin/Debug/net10.0" "$task_root/Caller/obj/Debug/net10.0"
sha256sum -c "$task_root/records/frozen.sha256" > "$record_root/frozen-check.log"
# Restore the frozen callers; never compile the canonical caller against a product.
for input in "$task_root"/frozen/KeyTimeParity.*.gz; do
  output_name=$(basename "$input" .gz)
  gzip -dc "$input" > "$task_root/runtime/$output_name"
done
for extension in dll pdb; do
  cp "$task_root/runtime/KeyTimeParity.CanonicalCaller.v134.$extension" "$task_root/Caller/bin/Debug/net10.0/"
done
for input in "$task_root"/frozen/Caller.Generated.*.gz; do
  output_name=$(basename "$input" .gz)
  gzip -dc "$input" > "$task_root/Caller/obj/Debug/net10.0/${output_name#Caller.Generated.}"
done
for name in PresentationCore WindowsBase System.Xaml DirectWriteForwarder; do
  cp "$PWD/artifacts/resource-reference-exception/oracle/$name.dll" "$task_root/runtime/"
done
dotnet build "$task_root/Metadata/Metadata.csproj" --nologo > "$record_root/metadata-build.log"
metadata_tool=$task_root/Metadata/bin/Debug/net10.0/Metadata.dll
dotnet "$metadata_tool" freeze "$task_root" > "$record_root/prelaunch-manifest.json"
COMPlus_ReadyToRun=0 dotnet "$task_root/runtime/KeyTimeParity.OracleHost.v134.dll" "$task_root/runtime/KeyTimeParity.CanonicalCaller.v134.dll" > "$record_root/genuine-oracle.json" 2> "$record_root/genuine-oracle.stderr"
dotnet "$metadata_tool" freeze "$task_root" > "$record_root/postlaunch-manifest.json"
cmp "$record_root/prelaunch-manifest.json" "$record_root/postlaunch-manifest.json"
