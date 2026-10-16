#!/usr/bin/env bash
set -euo pipefail
repo=$(cd "$(dirname "$0")/../.." && pwd)
cd "$repo"
dotnet=/workspace/toolchains/dotnet/dotnet
module=validation/XamlNodeType
candidate=${1:?Supply the built product System.Xaml.dll}
pdb=${2:?Supply its portable PDB}
reference=/workspace/toolchains/nuget/microsoft.windowsdesktop.app.ref/10.0.13/ref/net10.0/System.Xaml.dll
oracle=artifacts/reference-extension-oracle/System.Xaml.dll
for tool in Metadata Probe Audit Caller; do
  "$dotnet" build "$module/$tool" --nologo > "$module/records/${tool,,}-build.txt"
done
caller="$module/Caller/bin/Debug/net10.0/Caller.dll"
sha256sum "$caller" > "$module/records/caller-before-sha256.txt"
"$dotnet" "$module/Metadata/bin/Debug/net10.0/Metadata.dll" "$reference" > "$module/records/reference-metadata.json"
"$dotnet" "$module/Metadata/bin/Debug/net10.0/Metadata.dll" "$candidate" > "$module/records/product-metadata.json"
diff -u "$module/records/reference-metadata.json" "$module/records/product-metadata.json" > "$module/records/metadata-comparison.diff"
COMPlus_ReadyToRun=0 "$dotnet" "$module/Probe/bin/Debug/net10.0/Probe.dll" "$oracle" "$caller" > "$module/records/oracle.json"
COMPlus_ReadyToRun=0 "$dotnet" "$module/Probe/bin/Debug/net10.0/Probe.dll" "$candidate" "$caller" > "$module/records/product-probe.json"
diff -u "$module/records/oracle.json" "$module/records/product-probe.json" > "$module/records/probe-comparison.diff"
sha256sum "$caller" > "$module/records/caller-after-sha256.txt"
diff -u "$module/records/caller-before-sha256.txt" "$module/records/caller-after-sha256.txt" > "$module/records/caller-unchanged.diff"
"$dotnet" "$module/Audit/bin/Debug/net10.0/Audit.dll" "$candidate" "$pdb" > "$module/records/coverage.json"
sha256sum "$candidate" "$pdb" "$reference" "$oracle" "$caller" > "$module/records/verified-input-sha256.txt"
printf 'XamlNodeType: metadata, exhaustive enum caller, unchanged caller, and declaration-only audit passed.\n'
