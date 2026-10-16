#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
record_prefix=${2:-$PWD/validation/ModifierKeysValueSerializer/records/actor}
runner_parent=${3:-$PWD/validation/ModifierKeysValueSerializer/bin/actor-execution}
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
export DOTNET_PROCESSOR_COUNT=2
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c validation/ModifierKeysValueSerializer/records/frozen-source.sha256
sha256sum -c validation/ModifierKeysValueSerializer/records/frozen-caller-archives.sha256
for extension in dll pdb; do
 caller_fixture=validation/ModifierKeysValueSerializer/records/frozen-caller/ModifierKeysValueSerializer.Genuine.$extension
 if [[ ! -f $caller_fixture ]]; then gzip -dc "$caller_fixture.gz" > "$caller_fixture"; fi
done
for project in Metadata Evidence; do
 "$dotnet_cmd" build "validation/ModifierKeysValueSerializer/$project" -c Release -m:1 > "$record_prefix-$project-build.txt" 2>&1
done
sha256sum -c validation/ModifierKeysValueSerializer/records/frozen-caller.sha256
"$dotnet_cmd" build validation/ModifierKeysValueSerializer/FocusedTests -c Release -m:1 -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
for mode in plain coverage; do
 execution_dir=$runner_parent/$mode
 mkdir -p "$execution_dir"
 cp -a validation/ModifierKeysValueSerializer/FocusedTests/bin/Release/net10.0/. "$execution_dir"/
 cp -a "$actor_dir"/. "$execution_dir"/
 if [[ $mode == coverage ]]; then
  "$dotnet_cmd" validation/ModifierKeysValueSerializer/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
 else
  "$dotnet_cmd" validation/ModifierKeysValueSerializer/Evidence/bin/Release/net10.0/Evidence.dll "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
 fi
done
"$dotnet_cmd" validation/ChangedCodeCoverage/bin/Release/net11.0/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest validation/ModifierKeysValueSerializer/records/coverage-manifest.json
"$dotnet_cmd" validation/ModifierKeysValueSerializer/Metadata/bin/Release/net10.0/Metadata.dll "$actor_dir/RPF.WindowsBase.dll" > "$record_prefix-public-metadata.json"
jq -f validation/ModifierKeysValueSerializer/normalize.jq "$record_prefix-public-metadata.json" > "$record_prefix-normalized-metadata.json"
cmp validation/ModifierKeysValueSerializer/records/reference-normalized.json "$record_prefix-normalized-metadata.json"
jq '.observations' validation/ModifierKeysValueSerializer/records/official-public-probe.json > "$record_prefix-oracle-observations.json"
jq '.observations' "$record_prefix-plain-runtime.json" > "$record_prefix-actor-observations.json"
cmp "$record_prefix-oracle-observations.json" "$record_prefix-actor-observations.json"
sha256sum -c validation/ModifierKeysValueSerializer/records/frozen-source.sha256
sha256sum -c validation/ModifierKeysValueSerializer/records/frozen-caller.sha256
