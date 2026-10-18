#!/usr/bin/env bash
set -euo pipefail
dotnet_path=${1:?Pass absolute dotnet path}
official_directory=${2:?Pass official desktop ref directory}
output_directory=${3:?Pass NEW absolute output directory}
fixture_directory=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
test ! -e "$output_directory"
mkdir -p "$output_directory"
for constant in ZEROARG_ARGS PUBLIC_TEXTCHANGE_CTOR TEXTCHANGE_SETTER; do
  expected=CS1729
  if [[ "$constant" == TEXTCHANGE_SETTER ]]; then expected=CS0200; fi
  if "$dotnet_path" build "$fixture_directory/NegativeCaller/NegativeCaller.csproj" -c Release \
    --artifacts-path "$output_directory/$constant" \
    -p:OfficialReferenceDirectory="$official_directory" -p:RuntimeIdentifier= \
    -p:DefineConstants="$constant" > "$output_directory/$constant.log" 2>&1; then
    echo "ERROR: compiler accepted $constant" >&2; exit 1
  fi
  rg -q "error $expected" "$output_directory/$constant.log"
done
echo 'PASS three separate SDK compiler negatives: zero-argument args, public TextChange ctor, TextChange setter.'
