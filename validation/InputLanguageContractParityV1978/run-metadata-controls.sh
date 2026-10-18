#!/usr/bin/env bash
set -euo pipefail
dotnet_path=${1:?Pass absolute dotnet path}
metadata_dll=${2:?Pass compiled Metadata.dll path}
reference_json=${3:?Pass canonical extracted JSON path}
output_directory=${4:?Pass private controls output directory}
mkdir -p "$output_directory"
for kind in owner inheritance abstract missing-method extra-method attribute nullable flags type-flags parameter parameter-type parameter-flags return protected missing-property accessor; do
  "$dotnet_path" "$metadata_dll" control "$reference_json" "$output_directory/$kind.json" "$kind"
  if "$dotnet_path" "$metadata_dll" compare "$reference_json" "$output_directory/$kind.json" > "$output_directory/$kind.log" 2>&1; then
    echo "ERROR: comparator accepted $kind" >&2
    exit 1
  fi
done
"$dotnet_path" "$metadata_dll" control "$reference_json" "$output_directory/whitespace.json" whitespace
"$dotnet_path" "$metadata_dll" compare "$reference_json" "$output_directory/whitespace.json" > "$output_directory/whitespace.log"
echo 'PASS sixteen named negative metadata controls and whitespace positive control.'
