#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
record_prefix=${2:-$PWD/validation/ModifierKeysConverter/records/actor}
execution_dir=${3:-$PWD/validation/ModifierKeysConverter/bin/actor-execution}
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
export DOTNET_PROCESSOR_COUNT=2
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c validation/ModifierKeysConverter/records/frozen-source.sha256
sha256sum -c validation/ModifierKeysConverter/records/frozen-caller.sha256
"$dotnet_cmd" build validation/ModifierKeysConverter/FocusedTests -c Release -m:1 -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
mkdir -p "$execution_dir"
cp -a validation/ModifierKeysConverter/FocusedTests/bin/Release/net10.0/. "$execution_dir"/
cp -a "$actor_dir"/. "$execution_dir"/
"$dotnet_cmd" validation/ModifierKeysConverter/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
"$dotnet_cmd" validation/ModifierKeysConverter/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
"$dotnet_cmd" validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/ModifierKeysConverter/records/coverage-manifest.json
"$dotnet_cmd" validation/ModifierKeysConverter/Probe/bin/Release/net10.0/Probe.dll "$actor_dir/RPF.WindowsBase.dll" > "$record_prefix-public-matrix.json"
"$dotnet_cmd" validation/ModifierKeysConverter/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/RPF.WindowsBase.dll" > "$record_prefix-public-metadata.json"
jq -f validation/ModifierKeysConverter/normalize.jq "$record_prefix-public-metadata.json" > "$record_prefix-normalized-metadata.json"
cmp validation/ModifierKeysConverter/records/reference-normalized.json "$record_prefix-normalized-metadata.json"
jq '.observations' validation/ModifierKeysConverter/records/official-public-probe.json > "$record_prefix-oracle-observations.json"
jq '.observations' "$record_prefix-public-matrix.json" > "$record_prefix-actor-observations.json"
cmp "$record_prefix-oracle-observations.json" "$record_prefix-actor-observations.json"
