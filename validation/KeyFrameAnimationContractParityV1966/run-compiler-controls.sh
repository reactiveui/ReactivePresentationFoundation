#!/usr/bin/env bash
set -euo pipefail
dotnet_path=${1:?Pass absolute dotnet path}
official_directory=${2:?Pass genuine pinned desktop reference directory}
output_directory=${3:?Pass NEW absolute private control directory}
fixture_directory=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
test ! -e "$output_directory"
mkdir -p "$output_directory"
"$dotnet_path" build "$fixture_directory/GenuineCaller/GenuineCaller.csproj" -c Release \
  -p:OfficialReferenceDirectory="$official_directory" -p:RuntimeIdentifier= \
  > "$output_directory/positive.log" 2>&1
for constant in READONLY_CONTRACT OMIT_GETTER; do
  if "$dotnet_path" build "$fixture_directory/GenuineCaller/GenuineCaller.csproj" -c Release \
    --artifacts-path "$output_directory/$constant" \
    -p:OfficialReferenceDirectory="$official_directory" -p:RuntimeIdentifier= \
    -p:DefineConstants="$constant" > "$output_directory/$constant.log" 2>&1; then
    echo "ERROR: compiler accepted incomplete interface implementation: $constant" >&2
    exit 1
  fi
  rg -q 'error CS0535' "$output_directory/$constant.log"
done
echo 'PASS genuine RIDless positive caller build and two CS0535 incomplete-accessor compiler controls.'
