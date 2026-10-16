#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
record_prefix=${2:-$PWD/validation/MatrixConversionParity/records/actor}
runner_parent=${3:-$PWD/validation/MatrixConversionParity/bin/actor-execution}
mkdir -p "$(dirname "$record_prefix")"
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
export DOTNET_PROCESSOR_COUNT=2
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c validation/MatrixConversionParity/records/frozen-source.sha256
for project in Genuine Metadata Evidence; do
 "$dotnet_cmd" build "validation/MatrixConversionParity/$project" -c Release -m:1 -nodeReuse:false -p:BuildInParallel=false -p:UseSharedCompilation=false > "$record_prefix-$project-build.txt" 2>&1
done
sha256sum -c validation/MatrixConversionParity/records/frozen-caller.sha256
"$dotnet_cmd" build validation/MatrixConversionParity/FocusedTests -c Release -m:1 -nodeReuse:false -p:BuildInParallel=false -p:UseSharedCompilation=false -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
for mode in plain coverage; do
 execution_dir=$runner_parent/$mode
 mkdir -p "$execution_dir"
 cp -a validation/MatrixConversionParity/FocusedTests/bin/Release/net10.0/. "$execution_dir"/
 cp -a "$actor_dir"/. "$execution_dir"/
 if [[ $mode == coverage ]]; then
  "$dotnet_cmd" validation/MatrixConversionParity/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
 else
  "$dotnet_cmd" validation/MatrixConversionParity/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
 fi
done
"$dotnet_cmd" validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/MatrixConversionParity/records/coverage-manifest.json
"$dotnet_cmd" validation/MatrixConversionParity/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/RPF.WindowsBase.dll" > "$record_prefix-public-metadata.json"
jq -f validation/MatrixConversionParity/normalize.jq "$record_prefix-public-metadata.json" > "$record_prefix-normalized-metadata.json"
cmp validation/MatrixConversionParity/records/reference-normalized.json "$record_prefix-normalized-metadata.json"
jq '.observations' validation/MatrixConversionParity/records/official-public-probe.json > "$record_prefix-oracle-observations.json"
jq '.observations' "$record_prefix-plain-runtime.json" > "$record_prefix-actor-observations.json"
cmp "$record_prefix-oracle-observations.json" "$record_prefix-actor-observations.json"
sha256sum -c validation/MatrixConversionParity/records/frozen-source.sha256
sha256sum -c validation/MatrixConversionParity/records/frozen-caller.sha256
