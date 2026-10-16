#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
record_prefix=${2:-$PWD/validation/RectConversionParity/records/actor}
runner_parent=${3:-$PWD/validation/RectConversionParity/bin/actor-execution}
mkdir -p "$(dirname "$record_prefix")"
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
export DOTNET_PROCESSOR_COUNT=2
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c validation/RectConversionParity/records/frozen-source.sha256
for project in Genuine Metadata Evidence; do
 "$dotnet_cmd" build "validation/RectConversionParity/$project" -c Release -m:1 > "$record_prefix-$project-build.txt" 2>&1
done
sha256sum -c validation/RectConversionParity/records/frozen-caller.sha256
"$dotnet_cmd" build validation/RectConversionParity/FocusedTests -c Release -m:1 -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
for mode in plain coverage; do
 execution_dir=$runner_parent/$mode
 mkdir -p "$execution_dir"
 cp -a validation/RectConversionParity/FocusedTests/bin/Release/net10.0/. "$execution_dir"/
 cp -a "$actor_dir"/. "$execution_dir"/
 if [[ $mode == coverage ]]; then
  "$dotnet_cmd" validation/RectConversionParity/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
 else
  "$dotnet_cmd" validation/RectConversionParity/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
 fi
done
"$dotnet_cmd" validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/RectConversionParity/records/coverage-manifest.json
"$dotnet_cmd" validation/RectConversionParity/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/RPF.WindowsBase.dll" > "$record_prefix-public-metadata.json"
jq -f validation/RectConversionParity/normalize.jq "$record_prefix-public-metadata.json" > "$record_prefix-normalized-metadata.json"
cmp validation/RectConversionParity/records/reference-normalized.json "$record_prefix-normalized-metadata.json"
jq '.observations' validation/RectConversionParity/records/official-public-probe.json > "$record_prefix-oracle-observations.json"
jq '.observations' "$record_prefix-plain-runtime.json" > "$record_prefix-actor-observations.json"
cmp "$record_prefix-oracle-observations.json" "$record_prefix-actor-observations.json"
sha256sum -c validation/RectConversionParity/records/frozen-source.sha256
sha256sum -c validation/RectConversionParity/records/frozen-caller.sha256
