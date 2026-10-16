#!/usr/bin/env bash
set -euo pipefail
cd /workspace/ReactivePresentationFoundation
actor_dir=$(realpath "${1:?Pass the frozen root-built actor directory}")
task_dir=$PWD/validation/FontStretchValueParity
record_prefix=$task_dir/records/actor
execution_dir=$task_dir/bin/actor-execution
export DOTNET_ROOT=/workspace/toolchains/dotnet
export NUGET_PACKAGES=/workspace/toolchains/nuget
dotnet_cmd=$DOTNET_ROOT/dotnet
sha256sum -c "$task_dir/records/frozen-source.sha256"
sha256sum -c "$task_dir/records/frozen-caller.sha256"
sha256sum -c "$task_dir/records/frozen-validation.sha256"
"$dotnet_cmd" build "$task_dir/FocusedTests" -c Release -m:1 -p:ProductRoot="$actor_dir" > "$record_prefix-focused-build.txt" 2>&1
mkdir -p "$execution_dir"
cp -a "$task_dir/FocusedTests/bin/Release/net10.0/." "$execution_dir/"
cp -a "$actor_dir/." "$execution_dir/"
"$dotnet_cmd" "$task_dir/Evidence/bin/Release/net10.0/Evidence.dll" "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-plain" > "$record_prefix-plain.txt" 2>&1
"$dotnet_cmd" "$task_dir/Evidence/bin/Release/net10.0/Evidence.dll" "$actor_dir" "$execution_dir" "$execution_dir/FocusedTests.dll" "$record_prefix-coverage" --coverage --coverage-output "$record_prefix-coverage.cobertura.xml" --coverage-output-format cobertura > "$record_prefix-coverage.txt" 2>&1
"$dotnet_cmd" artifacts/content-focus-validation-v3/CoverageGate/ChangedCodeCoverage.dll --report "$record_prefix-coverage.cobertura.xml" --receipt "$record_prefix-coverage-receipt.json" --source-root "$PWD" --manifest "$task_dir/records/coverage-manifest.json"
"$dotnet_cmd" "$task_dir/Metadata/bin/Release/net10.0/Metadata.dll" "$actor_dir/PresentationCore.dll" > "$record_prefix-metadata.json"
"$dotnet_cmd" "$task_dir/Metadata/bin/Release/net10.0/Metadata.dll" --compare "$task_dir/records/reference-metadata.json" "$record_prefix-metadata.json" "$record_prefix" > "$record_prefix-declaration.txt"
sha256sum -c "$task_dir/records/frozen-source.sha256"
sha256sum -c "$task_dir/records/frozen-caller.sha256"
