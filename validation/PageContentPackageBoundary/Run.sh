#!/usr/bin/env bash
set -euo pipefail

script_dir="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
test_dll="${RPF_PAGE_BOUNDARY_DLL:-}"
if [[ -z "$test_dll" ]]; then
  artifacts_dir="${RPF_PAGE_BOUNDARY_ARTIFACTS:-$(mktemp -d /tmp/rpf-page-boundary.XXXXXX)}"
  dotnet build "$script_dir/Portable/Portable.csproj" \
    --artifacts-path "$artifacts_dir" \
    -p:RPFWpfGeneratorRoot="$artifacts_dir/generators" \
    -p:MinVerSkip=true -p:EnableSourceControlManagerQueries=false -v:q
  test_dll="$artifacts_dir/bin/Portable/debug/Portable.dll"
fi

for scenario in relationship required-resource getstream dispose document-relationship document-getstream document-dispose; do
  for opt_out in 0 1; do
    RPF_PACKAGE_BOUNDARY_SCENARIO="$scenario" RPF_PACKAGE_BOUNDARY_OPTOUT="$opt_out" RPF_PACKAGE_BOUNDARY_FLIP_SWITCH=0 \
      dotnet "$test_dll" --minimum-expected-tests 1 --output Detailed
  done
done

for scenario in relationship required-resource; do
  for opt_out in 0 1; do
    RPF_PACKAGE_BOUNDARY_SCENARIO="$scenario" RPF_PACKAGE_BOUNDARY_OPTOUT="$opt_out" RPF_PACKAGE_BOUNDARY_FLIP_SWITCH=1 \
      dotnet "$test_dll" --minimum-expected-tests 1 --output Detailed
  done
done
